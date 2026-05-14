# Speed Clone Technical Plan

## 1. Scope Ban Dau

Muc tieu cua ban vertical slice:

- Nen tang: PC
- Goc nhin: third-person, camera sau duoi xe
- Che do: offline
- Kieu choi: race thuần, khong item
- So xe: 1 xe nguoi choi, 3 AI
- So map: 1 map
- So lap: 3 lap
- Core systems: car controller, drift, nitro, lap/checkpoint, race flow, AI co ban, HUD

Nhung gi chua lam trong phase nay:

- Online multiplayer
- Item mode
- Nang cap xe sau tran
- Matchmaking
- Garage phuc tap
- Cosmetic progression

## 2. Core Experience

Cam giac can dat duoc:

- Xe tang toc nhanh, re xe nhay, de vao cua
- Drift la ky nang trung tam
- Nitro la phan thuong cho nguoi choi drift dep
- Toc do cao nhung van de doc duong
- Race ngan, de choi lai nhieu lan

## 3. Core Gameplay Loop

1. Vao Main Menu
2. Chon xe
3. Chon map
4. Tai scene race
5. Countdown 3-2-1-Go
6. Chay 3 lap
7. Drift de giu toc va nap nitro
8. Ve dich
9. Hien ket qua
10. Cho phep choi lai hoac quay ve menu

## 4. Input Mapping

Keyboard:

- `W`: accelerate
- `S`: brake / reverse
- `A`: steer left
- `D`: steer right
- `Left Shift`: drift
- `Space`: nitro
- `R`: respawn ve checkpoint gan nhat
- `Esc`: pause

Input system:

- Dung Unity Input System
- Tao action map `Driving`
- Tao action map `UI`

Actions can co:

- `Move` (Vector2)
- `Accelerate`
- `Brake`
- `Drift`
- `Nitro`
- `Respawn`
- `Pause`

## 5. Camera Design

Loai camera:

- Third-person chase camera
- Dat sau xe, hoi cao hon than xe
- Tu dong bam huong di chuyen cua xe

Hanh vi camera:

- Follow muot theo transform cua xe
- Look-ahead theo velocity / heading
- Tang FOV khi boost
- Lech nhe khi drift de tang cam giac truot
- Chong xuyen tuong bang sphere cast

Thong so khoi dau:

- Follow distance: `6.5`
- Follow height: `2.4`
- Position smooth time: `0.12 - 0.18`
- Rotation smooth speed: `8 - 10`
- Normal FOV: `68`
- Boost FOV: `80`
- Drift yaw offset: `8 - 12`

## 6. Vehicle Physics Direction

Khong theo huong realistic. Lam theo arcade controller.

Model dieu khien:

- Rigidbody-driven
- Tu tinh toan forward speed va lateral slip
- Giam ma sat ngang theo trang thai drift
- Tinh steering theo speed

Components tren xe:

- `Rigidbody`
- `CapsuleCollider` hoac `BoxCollider` body chinh
- Wheel mesh transforms
- Ground check points
- Center of mass offset
- VFX anchors
- Camera target

State machine cua xe:

- `Idle`
- `Driving`
- `Drifting`
- `Boosting`
- `Airborne`
- `Respawning`

Thong so xe mau:

- Max speed: `160`
- Reverse speed: `25`
- Acceleration: `26`
- Brake force: `22`
- Turn rate low speed: `95`
- Turn rate high speed: `55`
- Base grip: `1.0`
- Drift grip: `0.72`
- Nitro force: `40`
- Nitro duration per use: `1.0 - 1.5s`

## 7. Drift System

Dieu kien vao drift:

- Xe dang grounded
- Toc do lon hon nguong toi thieu
- Nguoi choi dang steer trai hoac phai
- Bam giu `Left Shift`

Khi drift:

- Giam lateral grip
- Tang steering response
- Xe nghieng / quay visual nhe
- Bat tire smoke
- Tinh `drift score` dua tren:
  - drift duration
  - speed khi drift
  - steering consistency
  - slip angle hop le

Ket qua drift:

- Nap thanh nitro
- Co the thuong `mini boost` khi tha drift dung luc

Ban dau giu don gian:

- Drift hop le => cong nitro theo thoi gian
- Dam tuong => ngat drift, mat combo

## 8. Nitro System

Thanh nitro:

- Gia tri `0 -> 100`
- Muc tieu UI ro rang, de doc

Nguon nap:

- Drift hop le
- Ve dich lap sach

Khi kich hoat nitro:

- Tru mot luong nitro
- Tang acceleration
- Tang max speed tam thoi
- Tang FOV
- Bat VFX speed lines / glow

Thong so khoi dau:

- Nitro consume per use: `25`
- Nitro gain per second drift: `10 - 15`
- Nitro speed bonus: `20 - 30`
- Nitro accel multiplier: `1.35 - 1.6`

## 9. Race Rules

Race setup:

- 4 racers tong cong
- 3 laps
- Rolling start khong can, dung standing start

Dieu kien xep hang:

1. So lap hoan thanh
2. Checkpoint index
3. Khoang cach den checkpoint tiep theo
4. Tong thoi gian

Rule bat buoc:

- Phai qua dung thu tu checkpoint
- Moi lap phai cat start/finish sau khi da qua checkpoint cuoi
- Neu ra ngoai track qua lau hoac bi ket, nguoi choi co the respawn

## 10. Track Design For First Map

Map dau tien nen co:

- 1 vong trong `60 - 90` giay
- 1 doan thang dai de hoc boost
- 2 cua vua
- 2 cua gat de hoc drift
- 1 doan S cong
- Wall ro rang 2 ben
- Shortcut de sau

Objects trong track:

- Road mesh
- Boundaries
- Checkpoint triggers
- Respawn points
- Direction arrows
- Start/finish gate

## 11. AI Design

AI ban dau:

- Chay theo waypoint path
- Moi waypoint co target speed
- AI steer ve point tiep theo
- AI brake truoc cua gat
- AI co kha nang dung nitro tren doan thang

3 muc do:

- Easy: cham hon, vao cua an toan
- Normal: can bang
- Hard: bo cua tot hon, dung nitro hieu qua hon

Khong can lam:

- AI hoc duong
- AI tranh nhau phuc tap
- AI item logic

## 12. UI / UX

HUD trong race:

- Speedometer
- Lap counter
- Position
- Nitro bar
- Timer
- Countdown text
- Finish panel

Menu scenes:

- Main menu
- Car select
- Track select
- Results

## 13. Audio / VFX

Audio can co:

- Engine idle
- Engine accelerate loop
- Drift skid
- Nitro burst
- Wall hit
- Countdown
- Finish

VFX can co:

- Tire smoke
- Boost trail
- Speed lines
- Sparks khi quet tuong
- UI pulse khi full nitro

## 14. Scene Architecture

Scene de dung:

- `MainMenu`
- `Garage`
- `Race_Track01`

GameObjects chinh trong `Race_Track01`:

- `RaceManager`
- `PlayerSpawn`
- `AISpawn_01`
- `AISpawn_02`
- `AISpawn_03`
- `TrackWaypoints`
- `Checkpoints`
- `RespawnPoints`
- `HUDCanvas`
- `EventSystem`
- `Directional Light`
- `Global Volume`

## 15. Script Architecture

### Runtime/Core

- `GameBootstrap`
- `SceneLoader`
- `GameConstants`
- `GameEvents`

### Runtime/Input

- `PlayerInputReader`
- `InputActionInstaller`

### Runtime/Vehicle

- `CarController`
- `CarPhysics`
- `CarVisuals`
- `CarDriftController`
- `CarNitroController`
- `CarRespawnController`
- `WheelVisualUpdater`

### Runtime/Camera

- `FollowCameraController`
- `CameraCollisionSolver`
- `CameraFovController`

### Runtime/Race

- `RaceManager`
- `RaceCountdownController`
- `LapTracker`
- `Checkpoint`
- `CheckpointSequence`
- `RacePositionTracker`
- `FinishResultsBuilder`

### Runtime/AI

- `AIDriverController`
- `AIWaypointPath`
- `AIRecoveryController`

### Runtime/UI

- `HudController`
- `SpeedometerView`
- `NitroBarView`
- `LapView`
- `PositionView`
- `CountdownView`
- `ResultsPanelView`

### Runtime/Data

- `CarStats`
- `TrackDefinition`
- `RaceConfig`

## 16. Folder Structure

Muc tieu:

- Tach biet runtime va editor
- Tach theo system de de scale
- Khong de script lung tung trong `Assets/Scripts`

Chi tiet o file checklist va folder map.

## 17. Production Order

### Phase 1 - Vertical Slice Foundation

- Import xe va tao prefab player
- Tao map test don gian
- Car movement co ban
- Camera chase

### Phase 2 - Core Feel

- Drift
- Nitro
- Wall collision response
- Basic speed VFX

### Phase 3 - Race Rules

- Checkpoint
- Lap
- Countdown
- Finish logic
- Respawn

### Phase 4 - Opponents

- Waypoint path
- AI movement
- Position ranking

### Phase 5 - Presentation

- HUD
- Audio
- Results screen
- Basic menu flow

## 18. Definition Of Done For First Playable

Ban build dau tien duoc xem la dat khi:

- Vao duoc race tu menu
- Xe nguoi choi lai duoc bang ban phim
- Camera theo sau on dinh
- Drift va nitro hoat dong
- 3 AI chay duoc het duong
- Lap va checkpoint tinh dung
- HUD hien du thong tin
- Ket thuc race co bang ket qua
- Khong co loi nghiem trong chan race

