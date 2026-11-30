# TheAppleVR

## フック飛行とリパルサー

`VR_Test` の `ActionProvider` が移動を制御します。

フックはBulletの物理衝突ではなく、グリップを押した瞬間のRayで接続先を確定します。弾の飛行待ちはありません。最も手前の障害物を調べ、`Hookable Layers` に含まれ、かつ `attObj` タグを持つColliderだけに接続します。プレイヤー自身のColliderと、フック対象でないTriggerは除外します。手前に通常の壁があれば奥の対象には接続しません。

左右のコントローラーで同じ操作ができます。各手のグリップでその手のフックを発射・解除し、各手のトリガーでその手から噴射します。両手のフック・噴射は同時に使え、片側だけ解除しても反対側は継続します。力は加算しますが、重力と速度上限はプレイヤー全体で一度だけ適用します。

- グリップでフックを発射し、刺さった状態で握り続けると支点方向へ加速します。現在の速度に加算するため、横方向の慣性を残して軌道が曲がります。
- グリップを離すと、その速度のまま自由飛行します。支点から `Hook Release Distance` 以内を通る場合も、減速せず自動解除します。再発射はグリップを離してから握り直してください。
- トリガーを押している間、コントローラーの前方とは逆向きにジェット加速します。フック接続中も使用できます。後ろへ向けて前進、下へ向けて上昇、進行方向へ向けて減速できます。
- 空中では低い空気抵抗と重力、接地時は強めの摩擦が働きます。フック接続中も弱めの重力が働きます。

### 調整値

`ActionProvider` の Inspector の `Flight` で変更できます。左右の参照・入力は `Right Hand` / `Left Hand`、表示設定は `Visuals` にまとめています。既存のPrefab設定は新しい構造へ移行済みです。

| 項目 | VR_Test の設定／新規項目の初期値 | 効果 |
| --- | --- | --- |
| Pull Force | 25 | フック方向の加速度（m/s²） |
| Pull Response Time | 0.3 | 着弾から最大の引張力になるまでの秒数 |
| Drag | 0.12 | 空気抵抗。小さいほど解除後の慣性が長く残る |
| Max Speed | 40 | 飛行速度の上限（m/s） |
| Hook Release Distance | 1.5 | 支点付近で自動解除する距離（m） |
| Hooked Gravity Scale | 0.35 | フック接続中の重力倍率 |
| Repulse Force | 12 | ジェットの加速度（以前の瞬間的な反動から変更） |
| Jet Response Time | 0.15 | 噴射の立ち上がり・停止までの秒数 |
| Ground Drag | 6 | 着地後の減衰 |

### 着弾マーク

`Images/Circle` をプレイヤー用の小さなHUDとして表示します。右手は水色、左手はオレンジです。Rayで確定した着弾点をロープ・引張方向・マークが共用し、対象が動いても追従します。解除・失敗・復帰時に消え、背後の地点も表示しません。

マークは壁面ではなくカメラ前方のUI面に投影し、深度テストを無効にした専用シェーダーで描画します。このため壁に埋まらず、接続地点が遮蔽物の裏に回っても表示されます。VRのHUDとして方向を示す方式で、実際の着弾点と同じ奥行きに置く表示ではありません。

Canvas一つとImage二枚を起動時に生成し、射線チェックは発射時だけです。UI用のRaycasterや追加カメラは使用しません。`Marker Distance`・`Marker Size` と左右の色は Inspector で調整できます。

別シーンに導入する場合は両手の `Controller`・`Fire Point`・入力と、`Visuals` の `Marker Sprite`・`Marker Shader` を設定してください。両手の入力はXRのGripButton／TriggerButtonが初期値です。左の `Rope` が空、または右と同じ参照なら、右の描画設定から左専用ロープを起動時に生成します。

### コードとXR Originの構成

| ファイル | 担当 |
| --- | --- |
| `Assets/ActionProvider.cs` | XR Toolkitへの移動適用・各処理の呼び出し・復帰時リセット |
| `Assets/Scripts/Locomotion/VRHandController.cs` | 左右の入力、入力Actionの有効化、各手の状態 |
| `Assets/Scripts/Locomotion/RayGrappleHook.cs` | Rayの遮蔽判定・接続・解除・動く対象への追従 |
| `Assets/Scripts/Locomotion/VRFlightMotor.cs` | 加速・慣性・重力・減衰・速度上限 |
| `Assets/Scripts/Locomotion/VRHookVisuals.cs` | 左右ロープとCircleのHUD |

分離したクラスは `ActionProvider` が保持する通常のC#オブジェクトです。追加のMonoBehaviourをPrefabに並べる必要はありません。

XR Origin Prefabから、無効だった旧 `RepulseProvider`・`GrapplingHookProvider` と実処理のない `PlayerStageManager` を外しています。XRの追跡・入力管理・CharacterController・Mediator・BodyTransformer・GravityProviderは維持しています。`StageManager` から呼ぶ `VelocityZero()` も維持しています。

旧 `VR_Test 1` からの参照を壊さないため、旧移動スクリプトとBulletのアセット自体は残しています。現在のXR Originの飛行処理では使用しません。Bulletの物理コールバックも `ActionProvider` から切り離しました。

### 確認

Unity の `Tools > Validate VR Motion` で数値計算、別Physics Scene内のRay命中・遮蔽・射程・自己Collider除外・移動対象追従・左右独立、および入力リセットの回帰チェックを実行できます。
実機では「横移動中のフック着弾」「解除後の飛行」「フックと噴射の併用」「支点通過」「着地・復帰」を確認してください。

