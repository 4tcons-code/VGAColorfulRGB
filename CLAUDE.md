# Colorful RGB

Tool nhỏ thay thế iGame Center / iGC.Lite, dùng để chỉnh đèn RGB trên card Colorful iGame.
Viết bằng C# (.NET Framework 4, WinForms), build bằng `csc.exe` có sẵn trong Windows. Không cần SDK hay NuGet.
Giao thức chi tiết và cách thêm card mới: xem `docs/PROTOCOL.md`.

## Cấu trúc

- `src/ColorfulRGB.cs`: NVAPI I2C (`Nv`), giao thức card (`Card`), cấu hình (`Settings`), Windows Service (`Svc`), cửa sổ chỉnh màu (`MainForm`), gỡ cài đặt.
- `src/Common.cs`: phần dùng chung cho app và bộ cài: đường dẫn, quản lý service, shortcut, giao diện tối.
- `src/Setup.cs`: bộ cài. Nhúng `ColorfulRGB.exe` làm resource `app.exe`, chạy với quyền admin.
- `assets/icon.ico`: vòng RGB, ở giữa là biểu tượng iGame (lấy từ logo của hãng, đã bỏ chữ). Tác giả đã chọn dùng cả cho bản công khai; README có câu ghi rõ logo thuộc Colorful.
- `assets/admin.manifest`: `requireAdministrator`, chỉ gắn vào bộ cài.
- `build.bat` → `dist/ColorfulRGB-Setup-<VER>.exe`. Khi tăng phiên bản phải sửa ở 4 chỗ: `VER` trong build.bat, `App.Version` trong Common.cs, `AssemblyVersion`/`AssemblyFileVersion` trong ColorfulRGB.cs và Setup.cs.
- Tác giả là **4tcons**: `AssemblyCompany`, `Publisher` trong mục gỡ cài đặt, LICENSE (MIT).

## Kiến trúc chạy

- **Service `ColorfulRGB`** (LocalSystem, tự khởi động): `ColorfulRGB.exe --service`. Áp màu vào 3 lúc:
  - lúc boot (thử lại tối đa 60 lần, mỗi lần cách 2 giây),
  - sau khi máy ngủ dậy (`ResumeAutomatic`, chờ 3 giây),
  - khi đăng nhập (`SessionLogon`, chờ 2 giây).

  Log ghi ở `C:\ProgramData\ColorfulRGB\service.log`.
- **App** (quyền thường, không có icon khay): mở lên, đổi màu, lưu cấu hình, đóng cửa sổ là thoát. Mỗi lần chỉ mở một cửa sổ (EventWaitHandle `ColorfulRGB_show`). Card có ID chưa hỗ trợ thì app hiện ID đó (`Card.Leds == 0`).
- **Cấu hình** ở `C:\ProgramData\ColorfulRGB\config.ini` (`color=RRGGBB`, `brightness=0-100`, `off=0/1`). Bộ cài cấp quyền `BUILTIN\Users: Modify` cho thư mục này để app chạy quyền thường ghi được.
- **Cài vào** `C:\Program Files\ColorfulRGB`. Shortcut ở Start Menu và Desktop chung (Common). Mục gỡ cài đặt nằm ở `HKLM\...\Uninstall\ColorfulRGB`.
- **Gỡ:** `ColorfulRGB.exe --uninstall`. Nếu chưa có quyền admin thì tự xin UAC. Dừng và xóa service, xóa shortcut, registry, ProgramData, rồi tự xóa thư mục cài bằng `cmd`.
- Bộ cài tự dọn bản 1.0 cũ (cài theo user, tự chạy bằng HKCU Run) và chuyển cấu hình cũ sang ProgramData.

## Card đã kiểm chứng

- ID `0x5501` (RTX 5070 White, subsystem `7377:1501`): lệnh `0x0312`, đã kiểm tra trên đèn thật.
- `0x5502` và `0x6602` (lệnh `0x0401`) mới chỉ viết theo phần mềm gốc, chưa thử.

## Những điều đã kiểm chứng / cần nhớ

- NVAPI I2C chạy được từ service LocalSystem ở session 0 (trước khi đăng nhập) và từ app quyền thường.
- Khóa HKCU `Run` **không đáng tin**: khi thử reboot, Windows bỏ qua mục này. Đừng quay lại dùng cách đó; đã chuyển sang service.
- Card không lưu màu vào flash, nên phải áp lại mỗi lần boot.
- iGame Center / iGC.Lite ghi màu 30 lần mỗi giây và sẽ đè màu của tool. Phải gỡ nó.
- Với `csc` khi gọi từ bash: đường dẫn kiểu `src/x.cs` bị hiểu thành tùy chọn `/x.cs`. Gọi qua PowerShell hoặc build.bat, dùng đường dẫn `\`.
- Bộ cài chạy elevated nên tự động hóa giao diện (UIPI) không bấm được; người dùng phải tự bấm. Kiểm tra kết quả bằng service status và `service.log`.
- PowerShell 5.1 đọc `service.log` (UTF-8 không BOM) sẽ ra chữ lỗi font. Đọc bằng `Get-Content -Encoding UTF8`.
- Ký số: dùng chứng chỉ code signing tự tạo `CN=4tcons` trong `Cert:\CurrentUser\My`, ký bằng `Set-AuthenticodeSignature` kèm timestamp. Không bao giờ commit file `.pfx`.
