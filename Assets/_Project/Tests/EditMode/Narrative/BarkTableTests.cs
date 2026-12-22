using System;
using Eclipse.Narrative;
using NUnit.Framework;

namespace Eclipse.Tests.Narrative
{
    [TestFixture]
    public sealed class BarkTableTests
    {
        const string Header = "id;postava;situace;cs;en";

        [Test]
        public void Parse_HandlesBomCrlfAndBlankLines()
        {
            string csv = "\uFEFF" + Header + "\r\n" +
                         "\r\n" +
                         "T01;Tomas;greeting;Zdravím.;Morning.\r\n" +
                         "T02;Tomas;idle;Čekám.;Waiting.\r\n";

            var table = BarkTable.Parse(csv);

            Assert.That(table.All.Count, Is.EqualTo(2));

            var bark = table.All[0];
            Assert.That(bark.Id, Is.EqualTo("T01"));
            Assert.That(bark.Character, Is.EqualTo("Tomas"));
            Assert.That(bark.Situation, Is.EqualTo("greeting"));
            Assert.That(bark.Cs, Is.EqualTo("Zdravím."));
            Assert.That(bark.En, Is.EqualTo("Morning."));
            Assert.That(table.All[1].En, Is.EqualTo("Waiting."));
        }

        [Test]
        public void Parse_SkipsMalformedRows()
        {
            string csv = Header + "\n" +
                         "neplatný řádek\n" +
                         "T01;Tomas;idle;Chybí překlad.\n" +
                         "T02;Tomas;idle;Text.;Text.;navíc\n" +
                         ";Tomas;idle;Text.;Text.\n" +
                         "T03;;idle;Text.;Text.\n" +
                         "T04;Tomas; ;Text.;Text.\n" +
                         "T05;Tomas;idle;;Text.\n" +
                         "T06;Tomas;idle;Text.;\n" +
                         "T07;Tomas;rain;Prší.;It's raining.\n";

            var table = BarkTable.Parse(csv);

            Assert.That(table.All.Count, Is.EqualTo(1));
            Assert.That(table.All[0].Id, Is.EqualTo("T07"));
        }

        [Test]
        public void For_IsCaseInsensitiveAndFiltersBothKeys()
        {
            var table = BarkTable.Parse(Header + "\n" +
                "T01;Tomas;idle;Čekám.;Waiting.\n" +
                "T02;Tomas;night;Je tma.;It's dark.\n" +
                "A01;Anna;idle;Ahoj.;Hello.");

            var result = table.For("TOMAS", "IdLe");

            Assert.That(result.Count, Is.EqualTo(1));
            Assert.That(result[0].Id, Is.EqualTo("T01"));
            Assert.That(table.For("Anna", "rain"), Is.Empty);
            Assert.That(table.For("Petr", "idle"), Is.Empty);
        }

        [Test]
        public void TryPick_DoesNotRepeatWhenAlternativeExists()
        {
            var table = BarkTable.Parse(Header + "\n" +
                "T01;Tomas;idle;Jedna.;One.\n" +
                "T02;Tomas;idle;Dvě.;Two.\n" +
                "T03;Tomas;idle;Tři.;Three.");

            var rng = new Random(42);
            string lastId = null;

            for (int i = 0; i < 100; i++)
            {
                bool picked = table.TryPick("Tomas", "idle", lastId, rng, out var bark);

                Assert.That(picked, Is.True);
                Assert.That(bark.Id, Is.Not.EqualTo(lastId));
                lastId = bark.Id;
            }
        }

        [Test]
        public void TryPick_SingleOptionMayRepeat()
        {
            var table = BarkTable.Parse(Header + "\n" +
                "T01;Tomas;help;Pomoc!;Help!");

            var rng = new Random(42);

            Assert.That(table.TryPick("Tomas", "help", "T01", rng, out var bark), Is.True);
            Assert.That(bark.Id, Is.EqualTo("T01"));
        }

        [Test]
        public void TryPick_MissingSituationReturnsFalse()
        {
            var table = BarkTable.Parse(Header + "\n" +
                "T01;Tomas;idle;Čekám.;Waiting.");

            bool picked = table.TryPick("Tomas", "rain", null, new Random(42), out var bark);

            Assert.That(picked, Is.False);
            Assert.That(bark.Id, Is.Null);
        }

        [TestCase(false, 0f, "idle")]
        [TestCase(false, 0.3f, "idle")]
        [TestCase(true, 0f, "night")]
        [TestCase(true, 0.3f, "night")]
        [TestCase(false, 0.301f, "rain")]
        [TestCase(true, 0.301f, "rain")]
        [TestCase(true, 1f, "rain")]
        public void SituationFor_RespectsPriority(bool night, float rain, string expected)
        {
            Assert.That(BarkTable.SituationFor(night, rain), Is.EqualTo(expected));
        }
    }
}
