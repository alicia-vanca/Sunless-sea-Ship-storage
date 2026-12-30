using System;
using System.Collections.Generic;
using ShipStorage;

static class StoreTests
{
    static int failed;
    static void Check(string name, bool ok) { Console.WriteLine((ok ? "ok   " : "FAIL ") + name); if (!ok) failed++; }

    static int Main()
    {
        List<StoredShip> ships;
        Check("trống", Store.TryRead(null, out ships) && ships.Count == 0 && Store.TryRead("", out ships));
        Check("kho rỗng ghi null", Store.Write(new List<StoredShip>()) == null);
        var a = new StoredShip { Id = 104361, Hull = 40, Name = "Tàu; của,Hai+Bà=Trưng \"%\" 船" };
        a.Gear[102966] = 107457; a.Gear[102964] = 0;
        var b = new StoredShip { Id = 104361, Hull = 75, Name = "" };
        var text = Store.Write(new List<StoredShip> { a, b });
        Check("đọc lại hai tàu cùng loại", Store.TryRead(text, out ships) && ships.Count == 2);
        Check("tên và số liệu", ships[0].Name == a.Name && ships[0].Hull == 40 && ships[1].Name == "" && ships[1].Hull == 75);
        Check("trang bị", ships[0].Gear.Count == 2 && ships[0].Gear[102966] == 107457 && ships[0].Gear[102964] == 0);
        Check("ghi lại giống hệt", Store.Write(ships) == text);
        foreach (var bad in new[] { "một ghi chú lạ", "KHOTAU2;1,1,,a", "KHOTAU1;1,1", "KHOTAU1;x,1,,a", "KHOTAU1;1,-1,,a", "KHOTAU1;1,1,2=,a" })
            Check("từ chối: " + bad, !Store.TryRead(bad, out ships) && ships.Count == 0);
        return failed;
    }
}
