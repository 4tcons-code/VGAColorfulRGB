# Giao thức đèn RGB card Colorful iGame

Phân tích từ `iGameGCard.dll` và `iGameAPI.NVAPI.dll` trong iGC.Lite 2.0.0.4, chỉ nhằm mục đích tương thích. Phần cài đặt nằm trong `src/ColorfulRGB.cs` (các lớp `Nv` và `Card`).

## Đường truyền: NVAPI I2C

- Tìm GPU có **subsystem vendor `0x7377`** (Colorful). Đây là 16 bit thấp của `subSystemId` lấy từ `NvAPI_GPU_GetPCIIdentifiers`.
- Lấy các hàm qua `nvapi_QueryInterface` trong `nvapi64.dll`:

| Hàm | ID |
|---|---|
| `NvAPI_Initialize` | `0x0150E828` |
| `NvAPI_EnumPhysicalGPUs` | `0xE5AC921F` |
| `NvAPI_GPU_GetPCIIdentifiers` | `0x2DDFB66E` |
| `NvAPI_I2CWriteEx` | `0x283AC65A` |
| `NvAPI_I2CReadEx` | `0x4D7B0709` |

- Struct `NV_I2C_INFO_V3` (x64, 0x40 byte):

| Offset | Trường | Giá trị |
|---|---|---|
| 0x00 | version | `0x30040` |
| 0x09 | i2cDevAddress | `0x61 << 1` (địa chỉ 8-bit) |
| 0x10 | pbI2cRegAddress | con trỏ tới byte `0` |
| 0x18 | regAddrSize | ghi: `0`, đọc: `1` |
| 0x20 / 0x28 | pbData / cbSize | dữ liệu |
| 0x2C | i2cSpeed | `0xFFFF` (trường cũ, không dùng) |
| 0x30 | i2cSpeedKhz | enum `NV_I2C_SPEED`: 3 = 33 kHz, 5 = 200 kHz, 6 = 400 kHz |
| 0x34 | portId | `1` |
| 0x38 | bIsPortIdSet | `1` |

NVAPI I2C chạy được từ app quyền thường và cả từ service LocalSystem (session 0, trước khi đăng nhập).

## Gói tin

```
AA EF <cmdLo> <cmdHi> <payload ...> <sumLo> <sumHi>
```

`sum` là tổng 16-bit của mọi byte đứng trước nó.

### Hỏi ID: lệnh `0x0281`

1. Ghi `AA EF 81 02 1C 02` ở tốc độ 5.
2. Chờ 50 ms.
3. Đọc 0x40 byte ở tốc độ 3.

Card trả về `AA EF 81 02 <idLo> <idHi> <sumLo> <sumHi>`. Phần mềm gốc thử tối đa 5 lần.

Phần mềm gốc ánh xạ ID sang "type" nội bộ và số LED như sau:

| ID | type nội bộ | Số LED | Lệnh đặt màu |
|---|---|---|---|
| `0x6601` | 0x15 | 38 | khác, chưa phân tích |
| `0x5501` | 0x17 | 1 | `0x0312` |
| `0x5502` | 0x18 | 50 | `0x0401` |
| `0x6602` | 0x19 | 80 | `0x0401` |

### Đặt màu 1 vùng: lệnh `0x0312`

```
AA EF 12 03 01 FF R G B <sum>
```

Gửi ở tốc độ 6. Đã kiểm tra trên RTX 5070 White.

### Đặt màu từng LED: lệnh `0x0401`

```
AA EF 01 04 88 <N> (R G B) × N <sum>
```

Gửi ở tốc độ 6. Chưa thử trên phần cứng thật.

### Các lệnh khác thấy trong phần mềm gốc

- `0x0391`, `0x0311`, `0x0312` (dạng nhiều byte): một hiệu ứng đặc biệt cho type 0x17/0x18 (hàm `iGameGCard_Set_ZaWaLuDuo`), chưa phân tích kỹ.
- Card đời cũ được dò ở **địa chỉ I2C `0x58`**: ghi 6 byte vào reg 1 rồi đọc lại. Các ID `0x6600`, `0x7700`, `0x8800`, `0x9900` ứng với type 0x0B–0x0E. Chưa hỗ trợ.
- Không thấy lệnh lưu màu vào flash. Card quên màu khi mất điện, nên service phải áp lại mỗi lần bật máy.

## Thêm một card mới

1. Mở app. Dòng trạng thái hiện `Card ID xxxx chưa được hỗ trợ`, ghi lại ID đó.
2. Nếu ID thuộc bảng trên, chỉ cần thêm nó vào chỗ tính `leds` trong `Card.Find()`.
3. Nếu là ID mới, cần tìm lệnh đặt màu. Cách làm:
   - Cài iGame Center / iGC.Lite bản mới nhất.
   - Mở `iGameAPI\iGameGCard.dll` bằng một disassembler (Ghidra, IDA, hoặc capstone + pefile).
   - Tìm các chỗ gọi `iGameAPI_NVAPI_WriteToi2c`. Hàm dựng gói `AA EF ...` rẽ nhánh theo type, đọc nhánh tương ứng với ID của card.
   - Chữ ký hàm wrapper: `WriteToi2c(gpu, addr7, reg, regSize, data, size, speed)`.
4. Thử trên card thật, rồi cập nhật bảng ở README và gửi Pull Request.
