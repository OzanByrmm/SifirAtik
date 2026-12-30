using System;
using SifirAtik.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace SifirAtik
{
    /// <summary>Yıl takvimi ve yıl sonu karnesi.</summary>
    public partial class UI
    {
        RectTransform calendar; public bool CalendarOpen => calendar;
        static readonly Color OffDay = Data.Hex("F3C9C2"), EventDay = Data.Hex("CFE6B8"), ExamDay = Data.Hex("FBE3A6"), PlainDay = Data.Hex("FFFFFF");
        public void ToggleCalendar()
        {
            if (calendar) { calendar = null; Game.I.blocked = false; CloseModal(); return; } if (Blocking) return; CloseDrop(); Interaction.I.Cancel(); Game.I.blocked = true; var g = Game.I; var b = calendar = Modal(880, 660, $"{g.Year}. öğretim yılı"); CloseX(b, ToggleCalendar);
            var note = Txt(b, "", 18, Ink, TextAnchor.UpperLeft); Fill(note.rectTransform, 40, 0, 40, 574); var sub = Txt(b, "", 16, Soft, TextAnchor.UpperLeft); Fill(sub.rectTransform, 40, 0, 40, 602);
            void Tell(int yd) { int d = (g.Year - 1) * Game.YearLen + yd; var s = Game.On(yd); note.text = $"{Game.DateText(yd)}: {(s ? s.title : "Sıradan bir gün")}"; int left = d - g.day; sub.text = s && s.id != null ? s.description : left == 0 ? "Bugün " + g.Forecast(false).ToLower(Tr) : left == 1 ? "Yarın " + g.Forecast(true).ToLower(Tr) : ""; }
            for (int m = 0; m < 10; m++)
            {
                At(Txt(b, Game.MonthName[m], 17, m == g.Month ? Good : Soft).rectTransform, new Vector2(0, 1), new Vector2(40, -88 - m * 48), new Vector2(90, 42));
                for (int d = 0; d < 10; d++)
                {
                    int yd = m * 10 + d + 1; var s = Game.On(yd); bool past = yd < g.YearDay, today = yd == g.YearDay; var c = !s ? PlainDay : s.holiday ? OffDay : (s.locks & ActionKind.Travel) != 0 ? ExamDay : EventDay; if (past) c = Color.Lerp(c, Cream, .65f);
                    var cell = At(Box(b, today ? Good : c, "Gun"), new Vector2(0, 1), new Vector2(136 + d * 71, -88 - m * 48), new Vector2(67, 42)); var t = Txt(cell, Game.DayOfMonth(yd).ToString(), 16, today ? Color.white : past ? Color.Lerp(Soft, Cream, .4f) : Ink, TextAnchor.MiddleCenter); if (s && s.irreversible) t.Bold = true;
                    cell.gameObject.AddComponent<RowHover>().On = on => Tell(on ? yd : g.YearDay);
                }
            }
            Tell(g.YearDay);
        }
        void CloseX(RectTransform b, Action a) => At((RectTransform)Btn(b, "X", Clear, Soft, a).transform, Vector2.one, new Vector2(-14, -14), new Vector2(46, 44));

        void YearReport()
        {
            var g = Game.I; g.blocked = true; var b = Modal(620, 500, $"{g.Year}. yıl karnesi"); float kg = g.recycledKg - g.yearKg, sale = g.totalSales - g.yearSales; int clubs = g.yearWins;
            float score = Mathf.Clamp(g.Awareness * 40 + g.Clean * .2f + g.itibar * .2f + g.moral * .1f + Mathf.Min(10, clubs), 0, 100); string note = score >= 85 ? "Pekiyi" : score >= 70 ? "İyi" : score >= 55 ? "Orta" : "Geçer";
            Fill(Txt(b, note, 34, score >= 55 ? Good : Amber, TextAnchor.UpperRight).rectTransform, 0, 0, 40, 32); Fill(Txt(b, "Geri kazanılan atık\nToplam satış\nKulüp başarıları\nBilinç\nMoral\nİtibar", 19, Ink, TextAnchor.UpperLeft).rectTransform, 40, 0, 40, 104);
            Fill(Txt(b, $"{kg:#,0} kg\n{Data.TL(sale)}\n{clubs}\n%{g.Awareness * 100:0}\n{g.moral:0} / 100\n{g.itibar:0} / 100", 19, Ink, TextAnchor.UpperRight).rectTransform, 40, 0, 40, 104);
            Fill(Txt(b, "Yaz tatilinden sonra 12. sınıflar mezun olur, yeni öğrenciler gelir.", 16, Soft, TextAnchor.LowerLeft).rectTransform, 40, 108, 40);
            At((RectTransform)Btn(b, "Yeni yıla başla", Good, Color.white, () => { CloseModal(); g.blocked = false; g.NextDay(); }, 21).transform, new Vector2(1, 0), new Vector2(-40, 30), new Vector2(220, 56));
        }
    }
}
