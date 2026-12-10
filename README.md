# TheAppleVR

**左右のフックとジェット噴射を組み合わせて飛ぶ、Unity 製の VR アクションプロトタイプです。**

壁にフックを掛けて加速し、手を離した後も慣性を使って進みます。左右の手を別々に操作できるため、片手で支点を確保しながら、もう片方の噴射で軌道を変えられます。

[動かし方](#動かし方) · [操作](#操作) · [設計の工夫](#設計の工夫) · [コード構成](#コード構成) · [調整値](#調整値)

## 動かし方

- Unity **6000.3.14f1** でプロジェクトを開きます。
- タイトルから試す場合は [`Start`](Assets/Scenes/Start.unity)、フック飛行をすぐ試す場合は [`VR_Test`](Assets/Scenes/VR_Test.unity) を開いて Play します。
- 実機の入出力は OpenXR を使います。Unity Editor で XR ディスプレイが動作していない場合は、対象シーンで XR Device Simulator が自動起動します。

主な技術は **C#、XR Interaction Toolkit 3.3.1、OpenXR 1.16.1、Input System 1.19.0、URP 17.3.0** です。

## 操作

| 入力 | 動作 |
| --- | --- |
| 左右のグリップ | 押してフックを発射し、離して解除する |
| 左右のトリガー | コントローラーが向いている方向の逆へ加速する |
| ヘッドセットの向き・移動 | VR カメラの向きと位置に反映する |

## 設計の工夫

### 照準と接続の判定を共通化

グリップを押した瞬間の Raycast で接続先を確定します。手前の Collider が `Hookable Layers` に含まれ、`attObj` タグを持つときに接続します。通常の壁は奥の接続先を遮ります。プレイヤー自身の Collider と対象外の Trigger は判定から除外します。

照準と発射に同じ射程・遮蔽ルールを使い、発射前のマークと実際に接続できる地点を揃えています。接続後は着弾点を対象 Collider のローカル座標で保持し、対象が動いてもロープと引張方向が追従します。

### 両手の力を一つの飛行に合成

左右のフックと噴射はそれぞれ独立して操作できます。両手の力を一つの速度に合算し、重力と速度上限はプレイヤー全体で一度だけ適用します。

- グリップでフックを発射し、刺さった状態で握り続けると支点方向へ加速します。現在の速度に加算するため、横方向の慣性を残して軌道が曲がります。
- グリップを離すと、その速度のまま自由飛行します。支点から `Hook Release Distance` 以内を通る場合も、減速せず自動解除します。再発射はグリップを離してから握り直してください。
- トリガーを押している間、コントローラーの前方とは逆向きにジェット加速します。フック接続中も使用できます。後ろへ向けて前進、下へ向けて上昇、進行方向へ向けて減速できます。
- 空中では低い空気抵抗と重力、接地時は強めの摩擦が働きます。フック接続中も弱めの重力が働きます。

### 照準と着弾マークの表示

`Images/Circle` をプレイヤー用の小さなHUDとして表示します。右手は水色、左手はオレンジです。フックを接続していない間は、コントローラーで狙っている接続可能な地点に小さく半透明のマークが出ます。接続するとマークが大きくなり、ロープと同じ着弾点に固定されます。対象が動くと、ロープ・引張方向・マークも追従します。解除後は照準表示に戻ります。

着弾点の方向をカメラ前方の UI 面に投影します。深度テストを無効にした専用シェーダーにより、接続地点が遮蔽物の裏に回ってもマークを読めます。

Canvas 一つと Image 二枚を起動時に生成します。`Marker Distance`・`Marker Size` と左右の色は Inspector で調整できます。

## コード構成

```mermaid
flowchart LR
    Input["左右のコントローラー入力"] --> Hands["各手のフック・噴射状態"]
    Hands --> Hook["照準・接続判定"]
    Hands --> Flight["飛行計算"]
    Hook --> Flight
    Hook --> HUD["Player HUD・ロープ"]
    Flight --> Rig["XR Origin の移動"]
```

| ファイル | 担当 |
| --- | --- |
| [VRHandInput.cs](Assets/Scripts/Input/VRHandInput.cs) | グリップとトリガーの読み取り、入力アクションの管理 |
| [ActionProvider.cs](Assets/Scripts/Flight/ActionProvider.cs) | XR Origin への移動適用、各処理の呼び出し、復帰時のリセット |
| [VRHandController.cs](Assets/Scripts/Flight/VRHandController.cs) | 左右それぞれのフックと噴射の状態 |
| [VRFlightMotor.cs](Assets/Scripts/Flight/VRFlightMotor.cs) | 加速、慣性、重力、減衰、速度上限 |
| [Grapple](Assets/Scripts/Grapple/) | フックの照準・接続判定、動く対象への追従、左右のロープ描画 |
| [PlayerHUD](Assets/Scripts/PlayerHUD/) | 照準と着弾マーク、手元メニュー、カメラ追従 UI |
| [XR](Assets/Scripts/XR/) | ヘッドセットの姿勢追跡と Editor 用シミュレーター |
| [Stage](Assets/Scripts/Stage/) | ステージ管理、開始位置、ゴール判定 |
| [UI](Assets/Scripts/UI/) | 開始・終了ボタン、画面フェード、リザルト画面からの復帰 |

`ActionProvider` が入力、飛行、HUD、ロープ描画のクラスを初期化します。`StageManager` は復帰時に `ActionProvider.VelocityZero()` を呼び出します。

## 調整値

`ActionProvider` の Inspector の `Flight` で飛行を調整できます。左右の参照・入力は `Right Hand` と `Left Hand`、照準の見た目は `Visuals` にまとまっています。

| 項目 | VR_Test の値 | 効果 |
| --- | --- | --- |
| Pull Force | 25 | フック方向の加速度（m/s²） |
| Pull Response Time | 0.3 | 着弾から最大の引張力になるまでの秒数 |
| Drag | 0.12 | 空気抵抗。小さいほど解除後の慣性が長く残る |
| Max Speed | 40 | 飛行速度の上限（m/s） |
| Hook Release Distance | 1.5 | 支点付近で自動解除する距離（m） |
| Hooked Gravity Scale | 0.35 | フック接続中の重力倍率 |
| Repulse Force | 12 | ジェットの加速度（m/s²） |
| Jet Response Time | 0.15 | 噴射の立ち上がり・停止までの秒数 |
| Ground Drag | 6 | 着地後の減衰 |

別シーンに導入する場合は両手の `Controller`・`Fire Point`・入力と、`Visuals` の `Marker Sprite`・`Marker Shader` を設定してください。両手の入力はXRのGripButton／TriggerButtonが初期値です。左の `Rope` が空、または右と同じ参照なら、右の描画設定から左専用ロープを起動時に生成します。
