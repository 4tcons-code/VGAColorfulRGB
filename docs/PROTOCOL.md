# Colorful iGame RGB protocol

Worked out from `iGameGCard.dll` and `iGameAPI.NVAPI.dll` in iGC.Lite 2.0.0.4, for interoperability only. The implementation is in `src/ColorfulRGB.cs` (classes `Nv` and `Card`).

## Transport: NVAPI I2C

- Find the GPU whose **subsystem vendor is `0x7377`** (Colorful). That is the low 16 bits of `subSystemId` from `NvAPI_GPU_GetPCIIdentifiers`.
- Get the functions through `nvapi_QueryInterface` in `nvapi64.dll`:

| Function | ID |
|---|---|
| `NvAPI_Initialize` | `0x0150E828` |
| `NvAPI_EnumPhysicalGPUs` | `0xE5AC921F` |
| `NvAPI_GPU_GetPCIIdentifiers` | `0x2DDFB66E` |
| `NvAPI_I2CWriteEx` | `0x283AC65A` |
| `NvAPI_I2CReadEx` | `0x4D7B0709` |

- `NV_I2C_INFO_V3` struct (x64, 0x40 bytes):

| Offset | Field | Value |
|---|---|---|
| 0x00 | version | `0x30040` |
| 0x09 | i2cDevAddress | `0x61 << 1` (8-bit address) |
| 0x10 | pbI2cRegAddress | pointer to a `0` byte |
| 0x18 | regAddrSize | write: `0`, read: `1` |
| 0x20 / 0x28 | pbData / cbSize | data |
| 0x2C | i2cSpeed | `0xFFFF` (legacy field, unused) |
| 0x30 | i2cSpeedKhz | `NV_I2C_SPEED` enum: 3 = 33 kHz, 5 = 200 kHz, 6 = 400 kHz |
| 0x34 | portId | `1` |
| 0x38 | bIsPortIdSet | `1` |

NVAPI I2C works both from a normal user app and from a LocalSystem service (session 0, before login).

## Packets

```
AA EF <cmdLo> <cmdHi> <payload ...> <sumLo> <sumHi>
```

`sum` is the 16-bit sum of every byte before it.

### Query ID: command `0x0281`

1. Write `AA EF 81 02 1C 02` at speed 5.
2. Wait 50 ms.
3. Read 0x40 bytes at speed 3.

The card replies `AA EF 81 02 <idLo> <idHi> <sumLo> <sumHi>`. The vendor software retries up to 5 times.

The vendor software maps the ID to an internal "type" and LED count:

| ID | Internal type | LEDs | Color command |
|---|---|---|---|
| `0x6601` | 0x15 | 38 | different, not analyzed yet |
| `0x5501` | 0x17 | 1 | `0x0312` |
| `0x5502` | 0x18 | 50 | `0x0401` |
| `0x6602` | 0x19 | 80 | `0x0401` |

### Single-zone color: command `0x0312`

```
AA EF 12 03 01 FF R G B <sum>
```

Sent at speed 6. Verified on the RTX 5070 White.

### Per-LED color: command `0x0401`

```
AA EF 01 04 88 <N> (R G B) × N <sum>
```

Sent at speed 6. Not yet tested on real hardware.

### Other commands seen in the vendor software

- `0x0391`, `0x0311`, `0x0312` (multi-byte form): a special effect for types 0x17/0x18 (function `iGameGCard_Set_ZaWaLuDuo`), not analyzed in detail.
- Older cards are probed at **I2C address `0x58`**: write 6 bytes to register 1, then read back. IDs `0x6600`, `0x7700`, `0x8800`, `0x9900` map to types 0x0B–0x0E. Not supported yet.
- No command to save the color to flash was found. The card forgets its color on power loss, so the service has to re-apply it at every boot.

## Adding a new card

1. Open the app. The status line shows that your card ID is not supported yet; note the ID.
2. If the ID is in the table above, you only need to add it where `leds` is computed in `Card.Find()`.
3. If it is a new ID, you need to find its color command:
   - Install the latest iGame Center / iGC.Lite.
   - Open `iGameAPI\iGameGCard.dll` in a disassembler (Ghidra, IDA, or capstone + pefile).
   - Find the calls to `iGameAPI_NVAPI_WriteToi2c`. The function that builds the `AA EF ...` packets branches on the type; read the branch for your card's ID.
   - Wrapper signature: `WriteToi2c(gpu, addr7, reg, regSize, data, size, speed)`.
4. Test on the real card, update the table in the README, and open a Pull Request.
