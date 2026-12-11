# Colorful RGB

Tool nhỏ gọn để chỉnh đèn RGB trên card đồ họa **Colorful iGame**, thay cho phần mềm iGame Center / iGC.Lite của hãng.

- Một bộ cài khoảng 140 KB. Không quảng cáo, không chạy nền nặng, không cần cài thêm .NET (dùng .NET Framework 4 có sẵn trong Windows 10/11).
- **Tự áp màu ngay khi bật máy**, trước cả màn hình đăng nhập, nhờ một Windows Service nhẹ. Service cũng tự áp lại màu sau khi máy ngủ dậy.
- Chỉ mở app khi cần đổi màu: bấm chọn màu, chỉnh độ sáng, hoặc tắt đèn.

> Đây là dự án cộng đồng, **không phải phần mềm chính thức và không liên kết với Colorful**. Tên Colorful, iGame và biểu tượng iGame trong icon thuộc về Colorful Group; dự án chỉ dùng để chỉ rõ dòng card được hỗ trợ. Giao thức điều khiển được tìm ra bằng cách phân tích phần mềm chính hãng, chỉ nhằm mục đích tương thích. Bạn tự chịu trách nhiệm khi sử dụng.

## Card đã hỗ trợ

| ID card | Kiểu đèn | Card đã thử | Trạng thái |
|---|---|---|---|
| `0x5501` | 1 vùng | iGame RTX 5070 White | ✅ Đã kiểm tra trên card thật |
| `0x5502` | 50 LED | — | ⚠️ Viết theo phần mềm gốc, chưa thử |
| `0x6602` | 80 LED | — | ⚠️ Viết theo phần mềm gốc, chưa thử |

Nếu bạn dùng card Colorful khác, mở app lên. Dòng trạng thái sẽ hiện **ID card của bạn**. Hãy gửi ID đó kèm tên card qua [Issues](../../issues) để mọi người cùng bổ sung (xem phần **Đóng góp** bên dưới).

## Cài đặt

1. Tải `ColorfulRGB-Setup-x.y.z.exe` ở mục [Releases](../../releases).
2. Chạy bộ cài và bấm **Yes** khi Windows hỏi quyền admin. Cần quyền này để tạo service áp màu lúc khởi động.
3. **Gỡ iGame Center / iGC.Lite** nếu máy còn cài. Phần mềm đó liên tục ghi màu nên sẽ đè màu của tool này.

Bộ cài được ký số bằng chứng chỉ tự tạo đứng tên **4tcons**. Vì chứng chỉ này không do tổ chức chứng thực cấp, Windows SmartScreen có thể vẫn cảnh báo. Khi đó bấm **More info → Run anyway**. Ai không yên tâm có thể tự build từ mã nguồn (xem bên dưới).

**Gỡ cài đặt:** vào *Settings → Apps → Colorful RGB → Uninstall*.

## Cách hoạt động

| Thành phần | Vị trí |
|---|---|
| App và service | `C:\Program Files\ColorfulRGB\ColorfulRGB.exe` |
| Service | `ColorfulRGB` (chạy `ColorfulRGB.exe --service`, tự khởi động) |
| Cấu hình | `C:\ProgramData\ColorfulRGB\config.ini` |
| Nhật ký service | `C:\ProgramData\ColorfulRGB\service.log` |

Card không tự lưu màu khi tắt máy. Vì vậy service áp lại màu mỗi khi bật máy, khi máy ngủ dậy và khi đăng nhập. Lệnh được gửi qua bus I2C của GPU thông qua NVAPI, tức driver NVIDIA có sẵn, nên không cần cài driver riêng.

## Tự build

Chỉ cần Windows, không cần Visual Studio hay SDK:

```bat
build.bat
```

Kết quả nằm trong `dist\`. Trình biên dịch dùng là `csc.exe` của .NET Framework 4, có sẵn trong Windows.

```
src/ColorfulRGB.cs   app, service, NVAPI I2C, giao thức card
src/Common.cs        phần dùng chung: đường dẫn, service, giao diện
src/Setup.cs         bộ cài (nhúng sẵn ColorfulRGB.exe)
assets/              icon, manifest xin quyền admin cho bộ cài
docs/PROTOCOL.md     giao thức I2C và cách thêm card mới
```

## Đóng góp

Rất mong mọi người bổ sung thêm các dòng card Colorful khác.

- **Chỉ có card, không biết code:** mở Issue, ghi tên card và ID hiện trong app. Nếu được, gửi kèm file `service.log`.
- **Biết code:** đọc [docs/PROTOCOL.md](docs/PROTOCOL.md). Thêm card mới thường chỉ cần sửa `Card.Find()` và `Card.SetColor()` trong `src/ColorfulRGB.cs`. Sau đó gửi Pull Request, ghi rõ card đã thử là card nào.

Các ý tưởng còn bỏ ngỏ: hiệu ứng (nhịp thở, cầu vồng), card dùng địa chỉ I2C `0x58` (đời cũ), và card AMD/Intel của Colorful.

## English summary

Lightweight RGB control for **Colorful iGame** graphics cards, replacing the vendor's iGame Center / iGC.Lite.

- A tiny Windows service applies your saved color at boot (before login), after sleep, and at logon.
- The app is only needed to change the color.
- It talks to the card's RGB controller over the GPU's I2C bus through NVAPI.

Verified on the RTX 5070 White (ID `0x5501`). Other card IDs are welcome: see [docs/PROTOCOL.md](docs/PROTOCOL.md). This is an unofficial project, not affiliated with or endorsed by Colorful; the Colorful and iGame names and the iGame emblem are trademarks of Colorful Group.

## Giấy phép

[MIT](LICENSE) © 2026 4tcons
