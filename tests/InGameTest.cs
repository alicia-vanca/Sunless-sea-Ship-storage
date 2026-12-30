using System.Linq;
using BepInEx;
using FailBetter.Core;
using Sunless.Game.ApplicationProviders;
using Sunless.Game.Data.SNRepositories;

// Chỉ dùng cho bản sao thử, không cài vào bản chơi thật.
[BepInPlugin("vi.local.shipstorage.test", "Ship Storage Test", "1.0.0")]
public class ShipStorageTest : BaseUnityPlugin
{
    static Quality Q(int id) { return QualityRepository.Instance.GetAll().First(q => q.Id == id); }
    public static string Set(int id, int level) { GameProvider.Instance.CurrentCharacter.AcquireQualityAtExplicitLevel(Q(id), level); return State(); }
    public static string Equip(int id) { Set(id, 1); GameProvider.Instance.CurrentCharacter.EquipThing(Q(id)); return State(); }
    public static string Save(string name) { var c = GameProvider.Instance.CurrentCharacter; Sunless.Game.Data.CharacterRepository.Instance.Save(name, c); return "saved " + name; }
    public static string State()
    {
        var c = GameProvider.Instance.CurrentCharacter;
        var slots = new[] { 102889, 102968, 102965, 102966, 102964, 102967, 102904 };
        return "STATE echo=" + c.GetEffectiveQualityLevel(WellKnownQualityProvider.Echo) + " hull=" + c.GetEffectiveQualityLevel(WellKnownQualityProvider.Hull)
            + "/" + c.GetEffectiveQualityLevel(WellKnownQualityProvider.MaxHull) + " crew=" + c.GetEffectiveQualityLevel(WellKnownQualityProvider.Crew)
            + "/" + c.GetEffectiveQualityLevel(WellKnownQualityProvider.Quarters) + " iron=" + c.GetEffectiveQualityLevel(WellKnownQualityProvider.Iron)
            + " gear=" + string.Join(" ", slots.Select(s => c.QualitiesPossessedList.FirstOrDefault(p => p.AssociatedQuality.Id == s)).Where(p => p != null)
                .Select(p => p.AssociatedQuality.Id + ":" + p.Level + ":" + (p.EquippedPossession == null ? "-" : p.EquippedPossession.AssociatedQuality.Id.ToString())).ToArray())
            + " ship=" + string.Join(" ", c.QualitiesPossessedList.Where(p => p.AssociatedQuality.AssignToSlot != null && p.AssociatedQuality.AssignToSlot.Id == 102889 && p.Level > 0).Select(p => p.AssociatedQuality.Id + "'" + p.Name + "'").ToArray())
            + " DESC=" + c.Description;
    }
}
