# Что перенесено из присланных скриптов

| Было | Стало | Как |
|---|---|---|
| Pistol: Fire, Line Trace, Decal, Sparks | `Weapon`, `ImpactMarks` | луч из камеры, отверстие живёт 10 с |
| Pistol: BP_PistolBullet | `BulletTracers` | летящий след вместо предмета |
| Pistol: Get Pistol (Q) | `Weapon.IsHolstered` | достать и убрать |
| Pistol: стрельба только в прицеле | `WeaponData.fireOnlyWhenAiming` | выключено, включается галкой |
| Pistol: Camera Shake on Hit | `CameraShake` | |
| Animation Blueprint | `LocomotionState` | те же переменные, может вести Animator |
| Punch: COMBO system | `ComboCounter`, `PlayerMelee` | те же окна 1.5, 0.8 и 1 с |
| Punch: Motion Warping | `PlayerMelee.Lunge` | короткий рывок к цели |
| Punch: HitEffectStart, HitEffectEnd | `HitFlash` | |
| Punch: Target Lock, Camera Target Lock | `PlayerTargetLock` | радиус 3.33 м, дальность 10 м, доводка 5 |
| Punch: Slide, Roll | `PlayerTraversal` | |
| Punch: Climb System, Vault System | `PlayerTraversal` | функций StartClimbing и Vault в файле не было, написаны заново |
| Punch: Timeline и TimeDilation (5, 6) | админ-меню, «Скорость времени» | |
| FpsMovement | `PlayerMotor` | переключатели, присед «зажать или нажать», без DOTween |
| HeadbobSystem | `HeadbobSystem` | в архиве файла не было, написан заново |
| Dynamic_Fps | `MotionController` | взят как есть |

Не перенесено:

- Ragdoll: нужно тело с костями, у мишени его нет.
- Mount MetaChar и Mount Character: сборка MetaHuman из частей, в виде от первого лица не нужна.
- Debug-рамки бота.
- `MouseRotator`: ограничен 35 градусами в каждую сторону, обзор делает `PlayerMotor`.
