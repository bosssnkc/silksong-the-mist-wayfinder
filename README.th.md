# The Mist WayFinder

[English](README.md) | **ภาษาไทย**

mod [BepInEx](https://github.com/BepInEx/BepInEx) สำหรับ **Hollow Knight: Silksong** ที่บอกทางออกที่ถูกในด่าน **The Mist** ไม่ต้องเล่น Needolin ให้ผีเสื้อบินนำทาง

## ความสามารถ

- ถ้าประตูที่ถูกอยู่ในจอ จะมีป้าย **EXIT ▼** อยู่เหนือประตู
- ถ้าประตูที่ถูกอยู่นอกจอ จะมีลูกศรที่ขอบจอ (→ ↗ ↑ …) ชี้ไปทางนั้น
- มุมซ้ายบนบอกว่าเหลือประตูที่ถูกอีกกี่บาน
- กด **F8** เพื่อเปิดหรือปิดตัวบอกทางระหว่างเล่น
- ซ่อนตัวเองตอน pause ตอนเปลี่ยนห้อง และตอนเปิดแผนที่หรือ inventory
- ถ้าเกมอัปเดตแล้ว mod ใช้ไม่ได้ จะปิดตัวเองอย่างปลอดภัย ไม่ทำให้เกมพังหรือเขียน log ซ้ำจนเต็ม
- ไม่ได้ patch โค้ดของเกม mod แค่อ่านค่าจากเกมแล้ววาดทับบนจอ

## หลักการทำงาน

ตอนโหลดแต่ละห้องในเขาวงกต `MazeController` ของเกมจะจับคู่ประตูและเลือกว่าบานไหนเป็นทางที่ถูก ผีเสื้อที่บินตอนเล่น Needolin ก็บินไปหาประตูบานเดียวกันนี้ mod อ่านคำตอบนั้นจากเกมโดยตรง:

| API ของเกม | ใช้ทำอะไร |
|---|---|
| `MazeController.NewestInstance` | หา controller ของห้องที่อยู่ตอนนี้ |
| `IsDoorLinkComplete` | รอให้เกมจับคู่ประตูเสร็จ |
| `EnumerateCorrectDoors()` | ดึงรายการประตูที่ถูก |
| `CorrectDoorsLeft` | นับประตูที่ถูกที่เหลือ |

mod อัปเดตรายการประตูที่ถูกทุก 0.25 วินาที และทุกเฟรมจะแปลงตำแหน่งประตูเป็นตำแหน่งบนจอแล้ววาดป้าย ถ้าเข้าด่านรอบหลังแล้วเกมเลือกเส้นทางใหม่ mod ก็จะบอกเส้นทางใหม่นั้น เพราะไม่ได้เก็บเส้นทางไว้

## สิ่งที่ต้องมี

- Hollow Knight: Silksong เวอร์ชัน **1.0.30000** (เวอร์ชันที่ใช้ทดสอบ build นี้)
- [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) แบบ x64 (ทดสอบกับ 5.4.23)

## ติดตั้ง

1. ติดตั้ง BepInEx 5 (x64) ลงในโฟลเดอร์เกม
2. ดาวน์โหลด zip ล่าสุดจากหน้า **Releases**
3. แตกไฟล์ลงในโฟลเดอร์เกม จะได้ `BepInEx/plugins/MistWayFinder/MistWayFinder.dll`
4. เปิดเกม จะเห็น **The Mist WayFinder** ในรายการ plugin ของ BepInEx

## ตั้งค่า

ไฟล์ `BepInEx/config/com.mistwayfinder.silksong.cfg` จะถูกสร้างตอนเปิดเกมครั้งแรก ถ้าลง mod Configuration Manager ไว้ ก็แก้ค่าในเกมได้เลย

| ค่า | ค่าเริ่มต้น | คำอธิบาย |
|---|---|---|
| `Enabled` | `true` | เปิดหรือปิดตัวบอกทาง |
| `ShowStatus` | `true` | แสดงจำนวนประตูที่ถูกที่เหลือ |
| `HideWhenNotPlaying` | `true` | ซ่อนป้ายตอน pause, ตอนเปลี่ยนห้อง, ตอนมีฉากคัตซีน และตอนที่ควบคุมตัวละครไม่ได้ (เปิดแผนที่ inventory หรือคุยกับ NPC) |
| `ToggleKey` | `F8` | ปุ่มเปิดหรือปิดตัวบอกทางในเกม |

## Build จาก source

ต้องมี .NET SDK 8 ขึ้นไป reference ของเกมมาจาก NuGet package `Silksong.GameLibs` จึง build ได้แม้ในเครื่องจะไม่ได้ลงเกม

```
dotnet build src/MistWayFinder/MistWayFinder.csproj -c Release
```

ถ้าอยากให้ copy DLL เข้าเกมทุกครั้งที่ build ให้สร้างไฟล์ `src/MistWayFinder/SilksongPath.props` ไฟล์นี้ถูก git ignore ไว้แล้ว

```xml
<Project>
  <PropertyGroup>
    <SilksongPath>C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong</SilksongPath>
  </PropertyGroup>
</Project>
```

`Silksong.GameLibs` ต้องตรงกับเวอร์ชันของเกม ถ้าเกมอัปเดต ให้เปลี่ยนเวอร์ชันของ package ใน `MistWayFinder.csproj` ตาม

## CI / Release

GitHub Actions (`.github/workflows/build.yml`) build ทุก push และทุก pull request แล้วอัปโหลด zip ไว้เป็น artifact ถ้า push tag เช่น `v0.1.0` workflow จะสร้าง GitHub Release พร้อมแนบ zip ให้

BepInEx 5 รับ version ของ plugin ได้แค่แบบเลขล้วน `X.Y.Z` CI ใช้ version เต็ม เช่น `0.1.0-ci.12` เป็นชื่อ zip และใส่เฉพาะส่วนที่เป็นเลขลงใน DLL

## ข้อจำกัดที่รู้อยู่

- ถ้าเกมอัปเดตแล้วเปลี่ยนชื่อหรือลบ `MazeController` และเมธอดที่ใช้อยู่ mod จะเขียน error ลง `BepInEx/LogOutput.log` ครั้งเดียวแล้วปิดตัวเองจนกว่าจะอัปเดต mod
- เกมไม่มีค่า public ที่บอกว่า "เปิดแผนที่อยู่" หรือ "เปิด inventory อยู่" mod เลยซ่อนป้ายทุกครั้งที่ควบคุมตัวละครไม่ได้แทน ป้ายจึงหายไปตอนคุยกับ NPC และตอนอื่นที่ขยับไม่ได้ด้วย
