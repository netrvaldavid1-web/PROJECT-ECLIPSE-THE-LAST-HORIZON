using System.Globalization;
using System.Linq;
using Eclipse.Narrative;
using NUnit.Framework;

namespace Eclipse.Tests.Narrative
{
    public class NoteTableTests
    {
        [Test]
        public void HarborNotes_AreCompleteAndUnique()
        {
            var all = NoteTable.Shared.All;
            Assert.AreEqual(12, all.Count);
            Assert.AreEqual(12, all.Select(n => n.Id).Distinct().Count());
            foreach (var n in all)
            {
                Assert.IsTrue(NoteTable.Shared.TryGet(n.Id, out var same) && ReferenceEquals(same, n));
                Assert.AreNotEqual(n.Cs, n.En, n.Id);
            }
        }

        [Test]
        public void HarborNotes_AreDatedBetweenEclipseAndGameStart()
        {
            var eclipse = new System.DateTime(2034, 10, 17); var start = new System.DateTime(2034, 10, 20);
            foreach (var n in NoteTable.Shared.All)
            {
                var d = System.DateTime.ParseExact(n.Date, "d.M.yyyy", CultureInfo.InvariantCulture);
                Assert.IsTrue(d >= eclipse && d < start, n.Id + " " + n.Date);
            }
        }

        [Test]
        public void Parse_SkipsHeaderBrokenAndDuplicateRows()
        {
            var t = NoteTable.Parse("id;datum;autor;nazev_cs;nazev_en;cs;en\na;1.1.2034;A;x;y;c;e\nb;chybi\na;1.1.2034;B;x;y;c;e\n");
            Assert.AreEqual(1, t.All.Count);
            Assert.AreEqual("A", t.All[0].Author);
            Assert.IsFalse(t.TryGet(null, out _));
            Assert.AreEqual(0, NoteTable.Parse(null).All.Count);
        }
    }
}
