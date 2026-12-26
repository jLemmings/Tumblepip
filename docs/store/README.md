# Google Play listing

Everything to enter in the [Play Console](https://play.google.com/console).

## Main store listing

The texts and images are in [`listing/`](listing), one folder per language. `en-US` is the default: Google shows its images wherever a language has none of its own. There is no `de-CH`, because Google Play doesn't support it. Swiss users see `de-DE`, so write that without "ß". Change them there, not in the Play Console: a change on `master` replaces the whole listing. `tool/ci/check_listing.py` checks Google's limits.

**Category:** Game, Puzzle

## App content

| Form | Answer |
| --- | --- |
| Privacy policy | `https://github.com/jLemmings/Tumblepip/blob/master/PRIVACY.md` |
| App access | Everything is available without special access |
| Ads | No ads |
| Content rating | Category "Game". No to violence, sexual content, language, drugs, gambling, location sharing and purchases. **Users can interact:** yes, players on the same Wi-Fi see the name each of them typed in. There is no chat |
| Target audience | 13 and over. Including younger children brings in the extra rules of the Families policy |
| Data safety | Collects no data and shares none. Names and moves go directly from phone to phone on the local network and never reach us |
| Advertising ID | Not used |
| Government, financial, health | None of these |

The dice are playing pieces: there is no betting, and nothing can be won or bought. Say so if a review asks about gambling.
