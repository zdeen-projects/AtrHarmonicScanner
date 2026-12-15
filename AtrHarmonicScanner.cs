// Copyright (c) 2026 Zoheib Deen
// Licensed under the MIT License. See LICENSE in the repository root.

#region Using declarations
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Windows.Media;
using System.Xml.Serialization;
using NinjaTrader.Cbi;
using NinjaTrader.Gui;
using NinjaTrader.Gui.Chart;
using NinjaTrader.Gui.Tools;
using NinjaTrader.Data;
using NinjaTrader.NinjaScript;
using NinjaTrader.NinjaScript.DrawingTools;
#endregion

namespace NinjaTrader.NinjaScript.Indicators
{
	public class AtrSwingPoint
	{
		public double Price;
		public int    BarIndex;
		public bool   IsHigh;
	}

	public class AtrPatternTemplate
	{
		public string Name;
		public double BLo, BHi;
		public double DIdeal;
	}

	public class AtrLiveRecord
	{
		public int    Id;
		public bool   IsFailed;
		public string Name;
		public bool   Bull;
		public AtrSwingPoint X, A, B, C, D;
		public double ZoneLo, ZoneHi;
		public int    FailedBar;
		public string ZoneTag, LabelTag;
		public List<string> Tags = new List<string>();
	}

	public class AtrHarmonicScanner : Indicator
	{
		private ATR atr;
		private List<AtrSwingPoint> swings;
		private List<List<string>> drawnTags;
		private List<AtrPatternTemplate> templates;
		private List<AtrLiveRecord> live;
		private List<string> history;

		private int    dir;
		private double hiP, loP;
		private int    hiBar, loBar;
		private bool   started;
		private int    tagId;
		private int    swingCount, patternCount, failedCount;

		#region Properties

		[NinjaScriptProperty]
		[Range(1, int.MaxValue)]
		[Display(Name = "ATR Period", GroupName = "1. Swings", Order = 1)]
		public int AtrPeriod { get; set; }

		[NinjaScriptProperty]
		[Range(0.5, 20.0)]
		[Display(Name = "Reversal (ATR multiples)", GroupName = "1. Swings", Order = 2)]
		public double ReversalAtrMult { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "Show Zigzag", GroupName = "1. Swings", Order = 3)]
		public bool ShowZigzag { get; set; }

		[NinjaScriptProperty]
		[Range(1.0, 20.0)]
		[Display(Name = "Ratio Tolerance (%)", GroupName = "2. Matching", Order = 1)]
		public double TolerancePct { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "Gartley", GroupName = "2. Matching", Order = 2)]
		public bool UseGartley { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "Bat", GroupName = "2. Matching", Order = 3)]
		public bool UseBat { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "Butterfly", GroupName = "2. Matching", Order = 4)]
		public bool UseButterfly { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "Crab", GroupName = "2. Matching", Order = 5)]
		public bool UseCrab { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "Deep Crab", GroupName = "2. Matching", Order = 6)]
		public bool UseDeepCrab { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "Show Forming Patterns", GroupName = "3. Forming and Failed", Order = 1)]
		public bool ShowForming { get; set; }

		[NinjaScriptProperty]
		[Range(5, 500)]
		[Display(Name = "Forming Expires After (bars)", GroupName = "3. Forming and Failed", Order = 2)]
		public int MaxFormingBars { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "Show Failed Patterns", GroupName = "3. Forming and Failed", Order = 3)]
		public bool ShowFailed { get; set; }

		[NinjaScriptProperty]
		[Range(1, 500)]
		[Display(Name = "Failed Fades After (bars)", GroupName = "3. Forming and Failed", Order = 4)]
		public int FailedFadeBars { get; set; }

		[NinjaScriptProperty]
		[Range(0.0, 5.0)]
		[Display(Name = "Zone Half-Height (ATR multiples)", GroupName = "4. Display", Order = 1)]
		public double ZoneAtr { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "Show Ratios in Label", GroupName = "4. Display", Order = 2)]
		public bool ShowRatios { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "Show Stats Panel", GroupName = "4. Display", Order = 3)]
		public bool ShowStats { get; set; }

		[NinjaScriptProperty]
		[Range(0, 15)]
		[Display(Name = "Recent Pattern List Length", GroupName = "4. Display", Order = 4)]
		public int ListLength { get; set; }

		[NinjaScriptProperty]
		[Range(1, 200)]
		[Display(Name = "Max Patterns On Chart", GroupName = "4. Display", Order = 5)]
		public int MaxPatterns { get; set; }

		[XmlIgnore]
		[Display(Name = "Bullish Color", GroupName = "4. Display", Order = 6)]
		public Brush BullColor { get; set; }
		[Browsable(false)]
		public string BullColorSerializable { get { return Serialize.BrushToString(BullColor); } set { BullColor = Serialize.StringToBrush(value); } }

		[XmlIgnore]
		[Display(Name = "Bearish Color", GroupName = "4. Display", Order = 7)]
		public Brush BearColor { get; set; }
		[Browsable(false)]
		public string BearColorSerializable { get { return Serialize.BrushToString(BearColor); } set { BearColor = Serialize.StringToBrush(value); } }

		[NinjaScriptProperty]
		[Display(Name = "Alert On Completed Pattern", GroupName = "5. Alerts", Order = 1)]
		public bool EnableAlerts { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "Alert On Forming Pattern", GroupName = "5. Alerts", Order = 2)]
		public bool AlertOnForming { get; set; }

		#endregion

		protected override void OnStateChange()
		{
			if (State == State.SetDefaults)
			{
				Description              = "Harmonic pattern scanner built on ATR swing pivots.";
				Name                     = "AtrHarmonicScanner";
				Calculate                = Calculate.OnBarClose;
				IsOverlay                = true;
				DisplayInDataBox         = false;
				DrawOnPricePanel         = true;
				IsSuspendedWhileInactive = true;

				AtrPeriod       = 14;
				ReversalAtrMult = 3.0;
				ShowZigzag      = false;

				TolerancePct = 5.0;
				UseGartley = true; UseBat = true; UseButterfly = true; UseCrab = true; UseDeepCrab = true;

				ShowForming    = true;
				MaxFormingBars = 60;
				ShowFailed     = true;
				FailedFadeBars = 30;

				ZoneAtr     = 0.5;
				ShowRatios  = true;
				ShowStats   = true;
				ListLength  = 5;
				MaxPatterns = 20;
				BullColor   = Brushes.Teal;
				BearColor   = Brushes.IndianRed;

				EnableAlerts   = true;
				AlertOnForming = false;
			}
			else if (State == State.DataLoaded)
			{
				atr       = ATR(AtrPeriod);
				swings    = new List<AtrSwingPoint>();
				drawnTags = new List<List<string>>();
				live      = new List<AtrLiveRecord>();
				history   = new List<string>();
				dir = 0;
				started = false;
				tagId = 0;
				swingCount = 0; patternCount = 0; failedCount = 0;

				templates = new List<AtrPatternTemplate>
				{
					new AtrPatternTemplate { Name = "Gartley",   BLo = 0.618, BHi = 0.618, DIdeal = 0.786 },
					new AtrPatternTemplate { Name = "Bat",       BLo = 0.382, BHi = 0.500, DIdeal = 0.886 },
					new AtrPatternTemplate { Name = "Butterfly", BLo = 0.786, BHi = 0.786, DIdeal = 1.272 },
					new AtrPatternTemplate { Name = "Crab",      BLo = 0.382, BHi = 0.618, DIdeal = 1.618 },
					new AtrPatternTemplate { Name = "Deep Crab", BLo = 0.886, BHi = 0.886, DIdeal = 1.618 },
				};
			}
		}

		protected override void OnBarUpdate()
		{
			if (CurrentBar < AtrPeriod + 1)
				return;

			double atrV = atr[0];
			double thr  = ReversalAtrMult * atrV;

			if (!started)
			{
				hiP = High[0]; hiBar = CurrentBar;
				loP = Low[0];  loBar = CurrentBar;
				started = true;
				return;
			}

			AtrSwingPoint found = null;

			if (dir == 0)
			{
				if (High[0] > hiP) { hiP = High[0]; hiBar = CurrentBar; }
				if (Low[0]  < loP) { loP = Low[0];  loBar = CurrentBar; }

				if (hiP - loP >= thr)
				{
					if (hiBar > loBar)
					{
						found = new AtrSwingPoint { Price = loP, BarIndex = loBar, IsHigh = false };
						dir = 1;
					}
					else
					{
						found = new AtrSwingPoint { Price = hiP, BarIndex = hiBar, IsHigh = true };
						dir = -1;
					}
				}
			}
			else if (dir == 1)
			{
				if (High[0] > hiP)
				{
					hiP = High[0]; hiBar = CurrentBar;
				}
				else if (hiP - Low[0] >= thr)
				{
					found = new AtrSwingPoint { Price = hiP, BarIndex = hiBar, IsHigh = true };
					dir = -1;
					loP = Low[0]; loBar = CurrentBar;
				}
			}
			else
			{
				if (Low[0] < loP)
				{
					loP = Low[0]; loBar = CurrentBar;
				}
				else if (High[0] - loP >= thr)
				{
					found = new AtrSwingPoint { Price = loP, BarIndex = loBar, IsHigh = false };
					dir = 1;
					hiP = High[0]; hiBar = CurrentBar;
				}
			}

			if (found != null)
			{
				swings.Add(found);
				swingCount++;
				while (swings.Count > 8)
					swings.RemoveAt(0);

				if (ShowZigzag && swings.Count >= 2)
				{
					var p = swings[swings.Count - 2];
					Draw.Line(this, "atrhz_zz_" + found.BarIndex, false,
						CurrentBar - p.BarIndex, p.Price, CurrentBar - found.BarIndex, found.Price,
						Brushes.Gray, DashStyleHelper.Dot, 1);
				}

				bool matched = false;
				if (swings.Count >= 5)
					matched = TryMatch(atrV);

				ResolveForming(found, matched);

				if (ShowForming && swings.Count >= 4)
					TryForming(atrV);
			}

			UpdateLive();

			if (ShowStats)
				DrawStats(atrV);
		}

		private bool IsEnabled(string name)
		{
			switch (name)
			{
				case "Gartley":   return UseGartley;
				case "Bat":       return UseBat;
				case "Butterfly": return UseButterfly;
				case "Crab":      return UseCrab;
				case "Deep Crab": return UseDeepCrab;
			}
			return false;
		}

		#region Completed patterns

		private bool TryMatch(double atrV)
		{
			int n = swings.Count;
			AtrSwingPoint X = swings[n - 5];
			AtrSwingPoint A = swings[n - 4];
			AtrSwingPoint B = swings[n - 3];
			AtrSwingPoint C = swings[n - 2];
			AtrSwingPoint D = swings[n - 1];

			bool bull = !X.IsHigh;
			double s  = bull ? 1.0 : -1.0;

			// Flip bearish
			double x = s * X.Price, a = s * A.Price, b = s * B.Price, c = s * C.Price, d = s * D.Price;

			if (!(a > x && b < a && b > x && c > b && c < a && d < c))
				return false;

			double xa  = a - x;
			double rB  = (a - b) / xa;
			double rBC = (c - b) / (a - b);
			double rD  = (a - d) / xa;

			double tol = TolerancePct / 100.0;

			if (rBC < 0.382 * (1.0 - tol) || rBC > 0.886 * (1.0 + tol))
				return false;

			AtrPatternTemplate best = null;
			double bestDev = double.MaxValue;

			foreach (var t in templates)
			{
				if (!IsEnabled(t.Name)) continue;
				if (rB < t.BLo * (1.0 - tol) || rB > t.BHi * (1.0 + tol)) continue;

				double dev = Math.Abs(rD - t.DIdeal) / t.DIdeal;
				if (dev > tol) continue;

				if (dev < bestDev)
				{
					bestDev = dev;
					best = t;
				}
			}

			if (best == null)
				return false;

			DrawPattern(best, bull, X, A, B, C, D, rB, rD, atrV);
			patternCount++;

			if (EnableAlerts && State == State.Realtime)
			{
				Alert("atrhz_done_" + CurrentBar, Priority.Medium,
					(bull ? "Bullish " : "Bearish ") + best.Name + " completed on " + Instrument.FullName + " " + BarsPeriod,
					NinjaTrader.Core.Globals.InstallDir + @"\sounds\Alert1.wav", 10,
					Brushes.Black, bull ? Brushes.Teal : Brushes.IndianRed);
			}

			return true;
		}

		private void DrawPattern(AtrPatternTemplate t, bool bull, AtrSwingPoint X, AtrSwingPoint A, AtrSwingPoint B, AtrSwingPoint C, AtrSwingPoint D,
			double rB, double rD, double atrV)
		{
			Brush col = bull ? BullColor : BearColor;
			var tags = new List<string>();
			string id = (tagId++).ToString();

			AtrSwingPoint[] pts = { X, A, B, C, D };
			for (int i = 0; i < 4; i++)
			{
				string tag = "atrhz_leg" + i + "_" + id;
				Draw.Line(this, tag, false,
					CurrentBar - pts[i].BarIndex, pts[i].Price,
					CurrentBar - pts[i + 1].BarIndex, pts[i + 1].Price,
					col, DashStyleHelper.Solid, 2);
				tags.Add(tag);
			}

			double half = ZoneAtr * atrV;
			string zoneTag = "atrhz_zone_" + id;
			Draw.Rectangle(this, zoneTag, false, CurrentBar - D.BarIndex, D.Price + half, -10, D.Price - half, col, col, 25);
			tags.Add(zoneTag);

			string name = (bull ? "Bull " : "Bear ") + t.Name;
			string text = name;
			if (ShowRatios)
				text += "  B " + rB.ToString("0.000") + "  D " + rD.ToString("0.000");

			string lblTag = "atrhz_lbl_" + id;
			double y = bull ? D.Price - half - 2 * TickSize : D.Price + half + 2 * TickSize;
			Draw.Text(this, lblTag, text, CurrentBar - D.BarIndex, y, col);
			tags.Add(lblTag);

			drawnTags.Add(tags);
			while (drawnTags.Count > MaxPatterns)
			{
				RemoveTags(drawnTags[0]);
				drawnTags.RemoveAt(0);
			}

			history.Add(Time[CurrentBar - D.BarIndex].ToString("yyyy-MM-dd HH:mm") + "  " + name);
			while (history.Count > 50)
				history.RemoveAt(0);
		}

		#endregion

		#region Forming and failed patterns

		private void TryForming(double atrV)
		{
			int n = swings.Count;
			AtrSwingPoint X = swings[n - 4];
			AtrSwingPoint A = swings[n - 3];
			AtrSwingPoint B = swings[n - 2];
			AtrSwingPoint C = swings[n - 1];

			bool bull = !X.IsHigh;
			double s  = bull ? 1.0 : -1.0;
			double x = s * X.Price, a = s * A.Price, b = s * B.Price, c = s * C.Price;

			if (!(a > x && b < a && b > x && c > b && c < a))
				return;

			double xa  = a - x;
			double rB  = (a - b) / xa;
			double rBC = (c - b) / (a - b);
			double tol = TolerancePct / 100.0;

			if (rBC < 0.382 * (1.0 - tol) || rBC > 0.886 * (1.0 + tol))
				return;

			AtrPatternTemplate best = null;
			double bestDev = double.MaxValue;

			foreach (var t in templates)
			{
				if (!IsEnabled(t.Name)) continue;
				if (rB < t.BLo * (1.0 - tol) || rB > t.BHi * (1.0 + tol)) continue;

				double target = a - t.DIdeal * xa;
				if (target >= c) continue;

				double mid = (t.BLo + t.BHi) / 2.0;
				double dev = Math.Abs(rB - mid) / mid;
				if (dev < bestDev)
				{
					bestDev = dev;
					best = t;
				}
			}

			if (best == null)
				return;

			double farFlip  = a - best.DIdeal * (1.0 + tol) * xa;
			double nearFlip = Math.Min(a - best.DIdeal * (1.0 - tol) * xa, c);
			double p1 = s * farFlip;
			double p2 = s * nearFlip;

			var rec = new AtrLiveRecord
			{
				Id     = tagId++,
				Name   = best.Name,
				Bull   = bull,
				X = X, A = A, B = B, C = C,
				ZoneLo = Math.Min(p1, p2),
				ZoneHi = Math.Max(p1, p2)
			};
			live.Add(rec);
			DrawForming(rec);

			if (AlertOnForming && State == State.Realtime)
			{
				Alert("atrhz_form_" + CurrentBar, Priority.Low,
					(bull ? "Bullish " : "Bearish ") + best.Name + " forming on " + Instrument.FullName + " " + BarsPeriod
						+ ", zone " + rec.ZoneLo.ToString("0.00") + " to " + rec.ZoneHi.ToString("0.00"),
					NinjaTrader.Core.Globals.InstallDir + @"\sounds\Alert2.wav", 10,
					Brushes.Black, bull ? Brushes.Teal : Brushes.IndianRed);
			}
		}

		private void DrawForming(AtrLiveRecord r)
		{
			RemoveTags(r.Tags);
			r.Tags.Clear();

			Brush col = r.Bull ? BullColor : BearColor;
			AtrSwingPoint[] pts = { r.X, r.A, r.B, r.C };
			for (int i = 0; i < 3; i++)
			{
				string tag = "atrhz_f" + r.Id + "_leg" + i;
				Draw.Line(this, tag, false,
					CurrentBar - pts[i].BarIndex, pts[i].Price,
					CurrentBar - pts[i + 1].BarIndex, pts[i + 1].Price,
					col, DashStyleHelper.Dot, 1);
				r.Tags.Add(tag);
			}

			r.ZoneTag = "atrhz_f" + r.Id + "_zone";
			Draw.Rectangle(this, r.ZoneTag, false, CurrentBar - r.C.BarIndex, r.ZoneHi, -3, r.ZoneLo, col, col, 12);
			r.Tags.Add(r.ZoneTag);

			r.LabelTag = "atrhz_f" + r.Id + "_lbl";
			double y = r.Bull ? r.ZoneLo - 2 * TickSize : r.ZoneHi + 2 * TickSize;
			Draw.Text(this, r.LabelTag, "(F) " + (r.Bull ? "Bull " : "Bear ") + r.Name, -3, y, col);
			r.Tags.Add(r.LabelTag);
		}

		private void DrawFailed(AtrLiveRecord r)
		{
			RemoveTags(r.Tags);
			r.Tags.Clear();

			var pts = new List<AtrSwingPoint> { r.X, r.A, r.B, r.C };
			if (r.D != null)
				pts.Add(r.D);

			for (int i = 0; i < pts.Count - 1; i++)
			{
				string tag = "atrhz_x" + r.Id + "_leg" + i;
				Draw.Line(this, tag, false,
					CurrentBar - pts[i].BarIndex, pts[i].Price,
					CurrentBar - pts[i + 1].BarIndex, pts[i + 1].Price,
					Brushes.Gray, DashStyleHelper.Dot, 1);
				r.Tags.Add(tag);
			}

			AtrSwingPoint last = pts[pts.Count - 1];
			string lblTag = "atrhz_x" + r.Id + "_lbl";
			double y = last.IsHigh ? last.Price + 2 * TickSize : last.Price - 2 * TickSize;
			Draw.Text(this, lblTag, "(x) " + (r.Bull ? "Bull " : "Bear ") + r.Name, CurrentBar - last.BarIndex, y, Brushes.Gray);
			r.Tags.Add(lblTag);
		}

		private void MarkFailed(AtrLiveRecord r)
		{
			r.IsFailed  = true;
			r.FailedBar = CurrentBar;
			failedCount++;
			DrawFailed(r);
		}

		private void ResolveForming(AtrSwingPoint newSwing, bool matched)
		{
			int n = swings.Count;
			if (n < 2) return;

			AtrSwingPoint prev = swings[n - 2];
			for (int i = live.Count - 1; i >= 0; i--)
			{
				var r = live[i];
				if (r.IsFailed || r.C.BarIndex != prev.BarIndex)
					continue;

				if (matched || !ShowFailed)
				{
					RemoveTags(r.Tags);
					live.RemoveAt(i);
				}
				else
				{
					r.D = newSwing;
					MarkFailed(r);
				}
			}
		}

		private void UpdateLive()
		{
			for (int i = live.Count - 1; i >= 0; i--)
			{
				var r = live[i];

				if (r.IsFailed)
				{
					if (CurrentBar - r.FailedBar > FailedFadeBars)
					{
						RemoveTags(r.Tags);
						live.RemoveAt(i);
					}
					continue;
				}

				if (CurrentBar - r.C.BarIndex > MaxFormingBars)
				{
					RemoveTags(r.Tags);
					live.RemoveAt(i);
					continue;
				}

				// Overshoot
				bool over = r.Bull ? Low[0] < r.ZoneLo : High[0] > r.ZoneHi;
				if (over)
				{
					if (ShowFailed)
					{
						MarkFailed(r);
					}
					else
					{
						RemoveTags(r.Tags);
						live.RemoveAt(i);
					}
					continue;
				}

				Brush col = r.Bull ? BullColor : BearColor;
				Draw.Rectangle(this, r.ZoneTag, false, CurrentBar - r.C.BarIndex, r.ZoneHi, -3, r.ZoneLo, col, col, 12);
				double y = r.Bull ? r.ZoneLo - 2 * TickSize : r.ZoneHi + 2 * TickSize;
				Draw.Text(this, r.LabelTag, "(F) " + (r.Bull ? "Bull " : "Bear ") + r.Name, -3, y, col);
			}
		}

		#endregion

		private void RemoveTags(List<string> tags)
		{
			foreach (string tag in tags)
				RemoveDrawObject(tag);
		}

		private void DrawStats(double atrV)
		{
			int forming = live.Count(r => !r.IsFailed);

			string text = "ATR Harmonic Scanner\n"
				+ "ATR(" + AtrPeriod + "): " + atrV.ToString("0.##") + "   Reversal: " + (ReversalAtrMult * atrV).ToString("0.##") + "\n"
				+ "Swings: " + swingCount + "   Patterns: " + patternCount + "   Forming: " + forming + "   Failed: " + failedCount;

			if (ListLength > 0 && history.Count > 0)
			{
				text += "\nRecent:";
				int start = Math.Max(0, history.Count - ListLength);
				for (int i = history.Count - 1; i >= start; i--)
					text += "\n  " + history[i];
			}

			Draw.TextFixed(this, "atrhzStats", text, TextPosition.TopRight, Brushes.White, new SimpleFont("Consolas", 10),
				Brushes.Transparent, Brushes.Black, 70);
		}
	}
}
