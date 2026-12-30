using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ShipStorage
{
    public sealed class StoredShip
    {
        public int Id;
        public int Hull;
        public string Name = "";
        // Ô trang bị -> món đang gắn, 0 là ô trống. Chỉ là ghi chú, món đồ vẫn thuộc về thuyền trưởng.
        public readonly Dictionary<int, int> Gear = new Dictionary<int, int>();
    }

    // Kho nằm trong Character.Description: game không đọc trường này nhưng vẫn lưu lại nguyên vẹn,
    // nên máy không có plugin vẫn mở được save và không làm mất kho.
    public static class Store
    {
        public const string Prefix = "KHOTAU1";

        // Trả về false nếu trường đang chứa dữ liệu lạ. Khi đó không được ghi đè.
        public static bool TryRead(string text, out List<StoredShip> ships)
        {
            ships = new List<StoredShip>();
            if (string.IsNullOrEmpty(text)) return true;
            var parts = text.Split(';');
            if (parts[0] != Prefix) return false;
            var found = new List<StoredShip>();
            foreach (var part in parts.Skip(1))
            {
                var cells = part.Split(',');
                var ship = new StoredShip();
                if (cells.Length != 4 || !Number(cells[0], out ship.Id) || !Number(cells[1], out ship.Hull)) return false;
                foreach (var pair in cells[2].Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var sides = pair.Split('=');
                    int slot, item;
                    if (sides.Length != 2 || !Number(sides[0], out slot) || !Number(sides[1], out item)) return false;
                    ship.Gear[slot] = item;
                }
                ship.Name = Uri.UnescapeDataString(cells[3]);
                found.Add(ship);
            }
            ships = found;
            return true;
        }

        public static string Write(IList<StoredShip> ships)
        {
            if (ships.Count == 0) return null;
            return Prefix + string.Concat(ships.Select(s => ";" + Text(s.Id) + "," + Text(s.Hull) + ","
                + string.Join("+", s.Gear.OrderBy(g => g.Key).Select(g => Text(g.Key) + "=" + Text(g.Value)).ToArray())
                + "," + Uri.EscapeDataString(s.Name ?? "")).ToArray());
        }

        private static string Text(int value) { return value.ToString(CultureInfo.InvariantCulture); }

        private static bool Number(string text, out int value)
        {
            return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }
    }
}
