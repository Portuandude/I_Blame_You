using IBlameYou.Player;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 장비 도감 (Player/Equipment/Data/GearCodex, 2026-12-06 가안)
    public class GearCodexTests
    {
        [Test]
        public void RecordsAndCountsOnlyKnownGear()
        {
            long mask = 0;
            Assert.AreEqual(0, GearCodex.Count(mask));
            mask = GearCodex.With(mask, (int)EquipmentId.ApprenticeRobe);
            mask = GearCodex.With(mask, (int)EquipmentId.SparkShoes);
            mask = GearCodex.With(mask, (int)EquipmentId.SparkShoes); // 두 번 껴도 하나
            Assert.AreEqual(2, GearCodex.Count(mask));
            Assert.IsTrue(GearCodex.Has(mask, (int)EquipmentId.SparkShoes));
            Assert.IsFalse(GearCodex.Has(mask, (int)EquipmentId.WoodStaff));
            Assert.AreEqual(mask, GearCodex.With(mask, -1), "범위 밖 번호는 무시");
            Assert.AreEqual(mask, GearCodex.With(mask, GearCodex.MaxGear));
            Assert.IsFalse(GearCodex.Has(mask, 70));
            long junk = GearCodex.With(mask, 60); // 아직 없는 번호(60)는 세지 않는다
            Assert.AreEqual(2, GearCodex.Count(junk));
        }

        [Test]
        public void SlotCountsAndSummary()
        {
            long mask = GearCodex.With(0, (int)EquipmentId.MossRobe);
            mask = GearCodex.With(mask, (int)EquipmentId.DownCape);
            mask = GearCodex.With(mask, (int)EquipmentId.CrystalStaff);
            Assert.AreEqual(2, GearCodex.CountOfSlot(mask, EquipSlot.Robe));
            Assert.AreEqual(1, GearCodex.CountOfSlot(mask, EquipSlot.Staff));
            Assert.AreEqual(0, GearCodex.CountOfSlot(mask, EquipSlot.Shoes));
            Assert.AreEqual($"로브 2/{EquipmentBook.OfSlot(EquipSlot.Robe).Count}", GearCodex.SlotHeader(mask, EquipSlot.Robe));
            Assert.AreEqual($"장비 도감 3/{EquipmentBook.All.Count}", GearCodex.Summary(mask));
            Assert.AreEqual(EquipmentBook.All.Count, GearCodex.Total);
            Assert.Less(GearCodex.Total, GearCodex.MaxGear, "장비가 62종을 넘으면 저장 방식을 늘려야 한다");
        }

        [Test]
        public void LineHidesUnseenGearAndShowsStatsOfSeen()
        {
            var def = EquipmentBook.Get(EquipmentId.ApprenticeRobe);
            Assert.AreEqual(GearCodex.UnseenLine, GearCodex.Line(0, def), "껴 본 적 없으면 이름·능력치 모두 숨김");
            long mask = GearCodex.With(0, (int)EquipmentId.ApprenticeRobe);
            Assert.AreEqual("견습생 로브 · 방어력 +4", GearCodex.Line(mask, def));
            Assert.AreEqual(GearCodex.UnseenLine, GearCodex.Line(mask, null));
        }

        [Test]
        public void IdsMatchTheirPositionSoMaskBitsStayStable()
        {
            for (int i = 0; i < EquipmentBook.All.Count; i++)
                Assert.AreEqual(i, (int)EquipmentBook.All[i].Id, "EquipmentBook 순서 = 번호 (도감 비트가 장비를 가리킨다)");
        }
    }
}
