# AR Piano Teacher

Mã dự án: 26117
Thành viên: Lê Thúy Hiền (20221847), Nguyễn Như Quỳnh (20231624)

Ứng dụng dạy piano cơ bản bằng thực tế tăng cường: in bàn phím giấy A4,
camera nhận marker, hiện 14 phím ảo và khối nốt rơi, nhận diện ngón trỏ
bằng MediaPipe BlazeHand, chấm điểm theo thời gian.

## Chuẩn bị
- Cài Unity Hub và Unity 6000.3.23f1 (Unity 6.3 LTS), kèm Android Build Support nếu muốn build APK.
- Cài Git và Git LFS (chạy một lần: git lfs install).
- Tạo tài khoản miễn phí trên developer.vuforia.com và tạo một License Key (loại Basic) cho riêng mình.

## Tải và mở dự án
1. git clone https://github.com/hien133333/AR_PianoTeacher.git
2. Mở thư mục vừa tải bằng Unity Hub, chờ nhập tài nguyên (lần đầu vài phút).
3. Window > Vuforia Configuration, dán License Key vào ô App License Key, rồi Ctrl+S.
4. Trong Vuforia Configuration, đặt Play Mode là WEBCAM và chọn đúng camera.
5. Mở cảnh Scenes/SampleScene và bấm Play. In tờ marker (tệp piano_marker_A4_2970x2100.jpg) ở khổ A4, tỉ lệ 100%, đưa vào camera.

## Tạo APK
1. File > Build Profiles, chọn Android, chỉ bấm cảnh Scenes/SampleScene.
2. Bấm Build, chờ khoảng 10 đến 30 phút.

Lưu ý: tệp cấu hình Vuforia chứa license key nên không đưa lên kho. Mỗi người tự tạo key riêng.