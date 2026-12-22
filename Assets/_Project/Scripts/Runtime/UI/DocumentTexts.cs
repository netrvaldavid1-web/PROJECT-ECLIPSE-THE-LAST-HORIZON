using Eclipse.Narrative;

namespace Eclipse.UI
{
    /// <summary>
    /// PROTOTYP: texty dokumentů pro archiv tabletu (flag "doc.&lt;id&gt;"). Ve fázi 7 je nahradí lokalizační tabulky.
    /// </summary>
    public static class DocumentTexts
    {
        public static bool TryGet(string id, out string title, out string body)
        {
            switch (id)
            {
                case "leaflet_council":
                    title = Loc.T("Leták Rady obnovy: Evakuace", "Restoration Council leaflet: Evacuation");
                    body = Loc.T(
                        "RADA OBNOVY – OZNÁMENÍ OBYVATELŮM\n\nZachovejte klid. Situace je pod kontrolou.\n\n• Zaregistrujte se v nemocnici (hlavní vchod, denně od 8:00 do 18:00).\n• Pitnou vodu a základní zásoby vydáváme pouze registrovaným.\n• Zákaz vycházení platí od 21:00 do 6:00.\n• Nevstupujte do uzavřených čtvrtí ani do blízkosti Pylonů.\n\nPomoc je na cestě.",
                        "RESTORATION COUNCIL – NOTICE TO RESIDENTS\n\nStay calm. The situation is under control.\n\n• Register at the hospital (main entrance, daily 8:00 to 18:00).\n• Drinking water and basic supplies are issued to registered residents only.\n• Curfew is in force from 21:00 to 6:00.\n• Do not enter closed districts or approach the Pylons.\n\nHelp is on the way.");
                    return true;
                case "note_okafor":
                    title = Loc.T("Ručně psaný vzkaz od pana Okafora", "Handwritten note from Mr. Okafor");
                    body = Loc.T(
                        "Poklade,\n\nodešel jsem do přístavu. Potřebuju sehnat součástky na generátor a pár věcí z lodi. Klíč je pod bednou u mola, kdybys mě hledala.\n\nZamkni za sebou a nikomu neotvírej. Vrátím se, než se setmí.\n\nTáta",
                        "Sweetheart,\n\nI've gone to the port. I need parts for the generator and a few things from the boat. The key is under the crate by the quay, in case you come looking for me.\n\nLock up behind you and don't open the door to anyone. I'll be back before dark.\n\nDad");
                    return true;
                case "pharmacy_list":
                    title = Loc.T("Seznam z lékárny (Lena)", "Pharmacy list (Lena)");
                    body = Loc.T(
                        "Inzulín (chlazený!)\nObvazy\nAntibiotika\n\nSpěchej.",
                        "Insulin (keep chilled!)\nBandages\nAntibiotics\n\nHurry.");
                    return true;
                default:
                    if (NoteTable.Shared.TryGet(id, out var note))
                    {
                        title = Loc.T(note.TitleCs, note.TitleEn);
                        body = Loc.T(note.Cs, note.En) + "\n\n" + note.Author + "\n" + note.Date.Replace(".", ". ");
                        return true;
                    }
                    title = id;
                    body = string.Empty;
                    return false;
            }
        }
    }
}
