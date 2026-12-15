# ATR Harmonic Scanner for NinjaTrader 8

A NinjaScript (C#) indicator that finds harmonic price patterns (Gartley, Bat, Butterfly, Crab, Deep Crab) using ATR-based swing points.

By **Zoheib Deen**, 2026.

## How it works
- **Swing detection:** builds a zigzag from swing highs and lows. A new swing is confirmed only when price reverses by a set multiple of ATR, so the swing size adapts to volatility.
- **Pattern matching:** checks each X-A-B-C-D sequence of swings against Fibonacci ratio rules for the B point, the BC retracement, and the D point, within a set tolerance. When more than one pattern fits, it keeps the one whose D ratio is closest to ideal.
- **Forming patterns:** once X-A-B-C is in place, it projects the zone where D should complete and draws it ahead of price.
- **Failed patterns:** if price overshoots the projected zone, or the next swing doesn't complete the pattern, it's marked as failed and fades after a set number of bars.
- **Stats panel:** shows the current ATR, reversal threshold, counts of swings, completed, forming, and failed patterns, and a list of recent patterns.
- **Alerts:** optional sound alerts for completed and forming patterns.

## Settings
| Group | Setting | Default |
|---|---|---|
| Swings | ATR Period | 14 |
| Swings | Reversal (ATR multiples) | 3.0 |
| Matching | Ratio Tolerance (%) | 5 |
| Matching | Pattern toggles | All on |
| Forming and Failed | Forming Expires After (bars) | 60 |
| Forming and Failed | Failed Fades After (bars) | 30 |
| Display | Zone Half-Height (ATR multiples) | 0.5 |
| Display | Max Patterns On Chart | 20 |

## Installation
1. Copy `AtrHarmonicScanner.cs` into `Documents/NinjaTrader 8/bin/Custom/Indicators/`.
2. Open the NinjaScript Editor in NinjaTrader 8 and compile (F5).
3. Add "AtrHarmonicScanner" to a chart.

## License
MIT. See `LICENSE`.

## Disclaimer
For educational purposes only. This is not financial advice, and past patterns do not guarantee future results.
