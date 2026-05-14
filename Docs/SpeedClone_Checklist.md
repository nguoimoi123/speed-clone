# Speed Clone Implementation Checklist

## 1. Asset Organization

- [ ] Doi ten thu muc `Assets/Modals` thanh `Assets/Models` neu muon dung chuan dat ten
- [ ] Dat model xe chinh vao `Assets/Models/Vehicles/PlayerCar`
- [ ] Tach materials, textures, prefabs
- [ ] Tao prefab `PlayerCar.prefab`
- [ ] Tao prefab `AICar.prefab`

## 2. Scene Setup

- [ ] Tao scene `MainMenu`
- [ ] Tao scene `Garage`
- [ ] Tao scene `Race_Track01`
- [ ] Them tat ca scene vao Build Settings
- [ ] Chuyen `Race_Track01` thanh scene race chinh

## 3. Input System

- [ ] Tao action map `Driving`
- [ ] Mapping day du cho keyboard
- [ ] Viet `PlayerInputReader`
- [ ] Test input steering / accelerate / brake / drift / nitro

## 4. Player Car

- [ ] Setup rigidbody va collider
- [ ] Chinh center of mass
- [ ] Viet `CarController`
- [ ] Viet `CarPhysics`
- [ ] Gioi han max speed
- [ ] Steering theo speed
- [ ] Brake va reverse
- [ ] Grounded check

## 5. Camera

- [ ] Tao `CameraTarget` tren xe
- [ ] Viet `FollowCameraController`
- [ ] Camera smooth follow
- [ ] Camera smooth rotate
- [ ] Camera collision solver
- [ ] FOV tang khi boost
- [ ] Drift offset nhe

## 6. Drift System

- [ ] Detect dieu kien vao drift
- [ ] Giam grip khi drift
- [ ] Tinh drift angle
- [ ] Spawn tire smoke
- [ ] Drift gain nitro
- [ ] Cancel drift khi cham tuong

## 7. Nitro System

- [ ] Tao nitro bar data
- [ ] Viet `CarNitroController`
- [ ] Nitro boost force
- [ ] Nitro speed cap bonus
- [ ] Nitro VFX
- [ ] Nitro SFX

## 8. Track Systems

- [ ] Tao duong dua test
- [ ] Tao start line
- [ ] Tao checkpoint sequence
- [ ] Tao respawn points
- [ ] Tao out-of-bounds zones
- [ ] Viet `LapTracker`

## 9. Race Flow

- [ ] Viet `RaceManager`
- [ ] Countdown 3-2-1-Go
- [ ] Lock input truoc `Go`
- [ ] Bat timer khi bat dau
- [ ] Xac dinh finish
- [ ] Hien results

## 10. AI

- [ ] Tao `AIWaypointPath`
- [ ] Tao duong waypoint quanh map
- [ ] Viet `AIDriverController`
- [ ] AI target speed theo waypoint
- [ ] AI brake truoc cua
- [ ] AI nitro o doan thang
- [ ] Tao 3 muc do kho

## 11. HUD

- [ ] Speedometer
- [ ] Nitro bar
- [ ] Lap text
- [ ] Position text
- [ ] Countdown text
- [ ] Finish panel
- [ ] Pause menu

## 12. Audio

- [ ] Engine loop
- [ ] Drift loop
- [ ] Nitro burst
- [ ] Collision hit
- [ ] Countdown
- [ ] Finish

## 13. Polish

- [ ] Camera tuning
- [ ] Handling tuning
- [ ] Wall collision tuning
- [ ] AI difficulty tuning
- [ ] UI readability pass
- [ ] First playable build test

## 14. Suggested Build Order

1. Player car movement
2. Camera
3. Drift
4. Nitro
5. Track checkpoints
6. Race flow
7. AI
8. HUD
9. Audio and VFX
10. Polish

