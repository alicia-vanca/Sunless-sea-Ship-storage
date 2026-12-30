# Ship Storage (Kho Tàu)

Plugin BepInEx 5 cho Sunless Sea: cất tàu ở xưởng London và đổi qua lại giữa các tàu.

- Mua tàu mới ở London thì luôn được hỏi: Thôi, bán tàu cũ hay giữ tàu cũ. Giữ thì trả đủ giá, không đủ tiền thì nút này bị khoá.
- Tàu trong kho nằm đầu danh sách của xưởng, bấm "Đổi tàu" để đổi với tàu đang lái.
- Mỗi tàu giữ tên, thân tàu và bộ trang bị riêng. Trang bị chỉ được ghi nhớ, món đồ vẫn thuộc về thuyền trưởng.
- Chữ mặc định là tiếng Anh, tự chuyển sang tiếng Việt khi có mod Việt hoá (`vi.sunlesssea.display`).
- Thuyền trưởng chết thì mất kho.

## Cài và gỡ

Chép `build/ShipStorage.dll` vào `BepInEx/plugins`. Gỡ thì xoá tệp đó. Kho nằm trong trường `Description` của nhân vật trong save,
game không dùng trường này nhưng vẫn lưu lại, nên máy không có plugin vẫn chơi được và không làm mất kho.

## Biên dịch

`sh build.sh [thư mục game]` trong Git Bash. `tests/InGameTest.cs` chỉ để thử trong bản sao game, không cài vào bản chơi thật.
