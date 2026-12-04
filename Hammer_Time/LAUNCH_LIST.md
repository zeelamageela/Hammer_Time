# Hammer Time: launch list

Last updated Nov 30 2026. Tick things off here; detail lives in `SESSION_HANDOFF.md`, `AUDIT.md` and the design docs.

## 0. Blockers to decide or fix first

- [x] **Ice ships** (Dec 1): venue ice, computer teams reading the ice, team read and practice stones are in every build; the tester checkboxes are gone except Test Ice. Play test a release build.
- [ ] **Win-loss records and standings are trustworthy** (section 1).

## 1. Career truth: records, standings, fields

- [ ] Check every way a result is recorded. Simulated games in round robin, Page playoff, single knockout, and quit and continue passed automated play on Nov 29; games played by hand are still to check.
- [x] **Playoff games between two AI teams were not in anyone's record** (fixed Dec 3: `SharedTournamentLogic.PlayAndRecord`; an automated career showed every playoff champion with 4-6 wins and league wins = losses; the hand-played Page and knockout paths still want a look) (found Dec 2 from a hand-played save): in an event the player plays, the player's own playoff games count and the simulated ones (`SharedTournamentLogic.SimulateMatch` in `PlayoffManager`, `_SingleK`, `_TripleK`) do not, so Saint-Pierre won the Rookie final and still shows 4-3. Events the league plays for itself (`LeagueWeek`) count every game. Decide one rule, then make both paths follow it. League wins still equal losses (62 = 62), so nothing is lopsided, only missing.
- [x] Team screen Income showed "$-550" (sign flipped, Dec 2); the money was right.
- [x] A playoff game counted twice: fixed; automated seasons showed no doubled records (Nov 29).
- [x] Standings show season wins and losses (the tour table used a record that was never updated).
- [x] Event records survive quitting mid-event (confirmed by automated play, Nov 29).
- [ ] Provincial standings (ranked by earnings) and tour standings (points) are accurate after each event.
- [ ] Simulated results are believable (stronger teams win more; the player's team is rated on the same scale as the others).
- [ ] **Standings in the profile** (built Nov 27, check the layout): tap the player's name, then Standings; tap the name again to go back.
- [x] The rest of the league plays every week and keeps its results (`LeagueWeek.cs`, Nov 29).
- [ ] Sponsor bonuses count in the profile earnings but not on the money list.
- [ ] Profile rank display may read the wrong list and fail to open (`AUDIT.md` A-11).
- [x] **Right teams in each event** (built Dec 3, `EventFields.cs`): tour stops are the whole 16-team tour; qualifiers are teams off the tour; club nights are clubmates; championships are the qualified field. Open events: **local** (purse under $25,000) are a quarter tour teams and the rest not; **international** (purse $25,000 or more: Tallinn, Big Ben's, Spring Ring, Easter Spiel, Festival Cup) draw the other teams from the better two thirds of the league by rating, and the league's own simulation follows the same cut. The player is never restricted: they choose the stream each week (decided Dec 3). Still to do: the league's own local events are not capped (tour teams crowd them in weeks with no tour stop, which is deliberate for now); the World Tour and Tour Championship rules below are the earlier plan.
    - **The World Championship** (16 teams): the year's top money earners. (User's rule.)
    - **The Tour Championship** (6 teams): the year's top tour points. (User's rule.)
- [ ] **Big Ben's Big Cash $piel balance** (Dec 3): a $160,000 purse ($80,000 to the winner) for a $10,000 fee equals the Players' Championship and is open to anyone with the cash, in week 10. Suggested: purse $100,000, fee unchanged. Play test first.
- [x] **Bug (fixed Dec 2, old-schedule path only; the calendar path decides by field):** missing out on the money cut closed the Tour Championship instead of the World Championship (`TournySelector.SetActiveTournies`, `if (champQual) ... else tourChampionship.complete = true`, in both copies).
- Confirmed Nov 27: the Tour Championship also requires the qualifier. `provQual` in code is really the **tour** qualifier.
- [ ] Rename `provQual` to match.
- [ ] **Entry requirements** (under discussion): some events open only to teams above an earnings or rank mark; the same rule picks the opponents.
- [ ] Team strength grows sensibly across a season and matches event level.
- [ ] **ACCURATE STANDINGS (user priority).** Built Nov 29 (`LeagueWeek.cs`), play test: after each week every other team enters at most one event, results and money are saved, no fees. Tour cards built Dec 3 (`TourCards.cs`): 16 cards, the player's reserved; the best AI team at each qualifier takes the card of the AI tour team lowest on tour points (weakest rating on ties), starting from 0 points; tour stops you play have each tour team away 15% of the time, with the best off-tour teams invited to fill the places. AI improvement built Dec 4 (`TeamGrowth.cs`, `Team.growth`, saved): on top of the weekly league ramp in `RebalanceTeamStrength`, each AI team learns every week (0.4, +0.4 on tour, +1.5 for winning an event, +0.5 for top four, capped at 25 points of skill total); by week 18 tour teams are about 17 points ahead of where they started, off-tour about 12, the best about 23. Not built: teams getting worse, the league ramp itself is unchanged. Still to do: cards changing hands between seasons (waits on Another season).
- [ ] **Weekly roundup** (built Nov 29, check it; restyle the `RoundupCard` object in Arena_Selector): shown on the first visit to the hub each week; one headline (title case, the player's name coloured) and the tournament winners (Nov 30; the user resized and renamed it Ring Round-Up), from `Assets/Resources/Headlines.csv`; a Roundup button on the standings screen reopens past weeks. The final week's results have no card before the season ends.

## 2. Features to build

- [ ] **Club nights** (built): play test, add the user's list, decide on the three existing ones. Remove the unused cash-game code and `Tourny_Home_2` afterwards.
- [ ] **A club night every week** at your club (built Nov 27, play test): you and 3 clubmates, from week 2. When a week has three other events, the third is held over.
- [x] No club night in championship weeks, unless none of the championships is affordable (decided Nov 27).
- [ ] **Club path** (decided Nov 27): at career start pick a club (or type a hometown) and a nationality. Club wins qualify you for the Club Championship mid-season, then Nationals, then the World Championship.
    - Five championships (confirmed Nov 27): Club (your hometown club), National (best in your country), World (the national champions), Players' (top money from all over), Tour (best after the tour circuit).
    - Fields (Nov 27): Club 4, Late Season Club 4 (assumed), National 12 (8 club champions + the next 4 best at home), Players' 8, Tour 6, World 14 (every country).
    - Missing a championship does not end the season: it is played out without the player (needs event simulation). Missing the Club Championship means no Nationals or Worlds that season.
    - [ ] **Calendar (18 weeks, user's amendments Nov 27).** One pick per week; skipped events are gone; tour stops only once qualified; all events are edited in `calendar` on the `TournySelector` object. Part 1 (weeks) and part 2 (championships, Nov 29) built, play test.
        1 Fall Rookie | 2 Jim Jumbo, Qualifier 1 | 3 Tony's Pizza, Qualifier 2 | 4 Match Town, Hokkaido | 5 LA Open, Qualifier 3 | 6 T. Rox, Swiss Cup | 7 Federal Bank, Last Chance Qualifier | 8 Tallinn, Prague
        9 **Club Championship** | 10 Big Ben's | 11 Spring Ring (assumed), Hat Classic | 12 Easter Spiel, US Open | 13 Festival Cup, Masters | 14 club night only
        15 **National** + **Late Season Club** (week to confirm) | 16 **Tour Championship** | 17 **Players'** | 18 **World**
        Club nights: weeks 2-8 count toward the Club Championship; none in weeks 9-10; weeks 11-14 count toward the Late Season Club Championship, for club teams not in the Nationals.
    - Your club has 8 other teams. Countries (14): Canada, United States, Japan, South Korea, Norway, Switzerland, Scotland, Denmark, Sweden, Finland, China, England, Italy, Germany.
    - Names: `TEAM_NAMES.csv` and `CHARACTERS.csv` (approved Nov 27) supply new careers. Check that renamed characters are swapped in everywhere else. Show the user every name list before it is published.
    - Clubmates: 8 characters eligible for the home country (that country's own first); fill the rest with local surnames. There is no "anywhere" group. Characters are the rivals and tour faces. League stays at 32 unless the user asks for 48.
    - League: 32 teams, 16 home (9 in your club, 7 champions of other clubs) and 16 foreign. Tour 16: 6 home, 10 foreign.
    - [ ] **Step 1, league** (committed Nov 27): new careers get 32 teams with a country, club and tour place; saved with the career. Older careers keep their old league. `Career_Menu` has the hometown field, a flag slider for nationality and the colour slider connected (flags in `Assets/Resources/Flags`). Play test.
    - [ ] Until a way onto the tour is built, the player counts as one of its 16 teams.
    - [x] **Hometown is the club** (decided Nov 27): the player types it or uses the generator.
    - [x] `TOWNS.csv` (8 per country, approved Nov 27) is in the game; the generator picks a town from the chosen country. The club audit's suggestions are applied.
    - [x] **Player marker lost after a knockout** (found in play, fixed Nov 29, confirmed by automated play): losing a single-knockout event cleared the flag that says which team is yours, so later events showed another team as you, played the wrong opponent and credited your results elsewhere.
    - [x] **Knockouts wiped season records** (found in play, fixed Nov 29, confirmed by automated play): every return to the bracket set the teams' histories aside again, so all 16 kept only the last game and the prize. Histories are now set aside once per event.
    - [x] **Qualifier prizes missing from standings** (fixed Nov 29, confirmed by automated play).
    - [x] **Game over at week 10** for a player who could not afford Big Ben's: a club night is now offered whenever nothing is affordable (Nov 29, confirmed by automated play).
    - [x] **Quit and Continue** (fixed Nov 29, confirmed by automated play): the career screen read a blank duplicate of the game settings, so Continue could go to the hub; and week 1 re-picked the team whenever the hub loaded.
    - [ ] Early money: a new career starts with $1,000 and $300 weekly costs; one automated career was broke after four weeks.
    - [ ] Calendar questions (audit, Nov 28): Qualifier 2 is in Russia; LA Open fee $1,000; Tallinn purse $50,000; Big Ben's has no dialogue.
    - [x] Endings 0 and 2 said the team ran out of money when it did not; ending 12 said World Champion for a Players' win (fixed Dec 2).
    - [ ] **Championship rules** (built Nov 29, play test; `Championships.cs`). Club: best three club nights of weeks 2-8 at 2 points a win, ties on point difference. Late Season: the same for weeks 11-17, played in week 18, not for World teams (Nov 30). National: 8 club champions + next 4 on money. World: national champion + best of each other country. Tour: top 6 points with a qualifier. Players': top 8 money. Missed ones are played out and shown on a card that passes the week.
    - [ ] Club night record and qualifying places: shown on the club night screen (Nov 29); decide whether the hub needs them too.
    - [x] Season endings now cover the Club, National and World titles and playing the National and World finals: endings 16-20, picked in `EndingPicker` (Dec 2, all 21 endings shown by automated play). The game-over dialogue was also being hidden by the dialogue system's own start-up; it now waits a frame.
    - [ ] Main menu trophy cabinet: all 24 cups added and matched to the events (Nov 29); check Row3 fits on a phone.
    - [ ] Check the new championship purses (defaults: 5,000 / 3,000 / 60,000 / 200,000) and set a World location.
    - [ ] Remove the old schedule code: the game is unlaunched, so old careers need no support.
    - [ ] **Trophies** (audited Nov 28): the 24 events have their own cups, matching the cabinet (Nov 29). Play test that winning each lights the right one. Cups lit during earlier testing may be wrong.
- [ ] **Practice stones** (built Nov 30, shipped Dec 1, play test): a **Practice stones** button on the event's home screen until your first shot of the event, up to four, with the ice board and no sweepers, then back to the event (`PracticeSession`). The read defaults to last time. **Ice Read** pips set what the team can tell you (+1 first stone at a venue, +1 a whole event there, +1 each for On-Ice Training 2 and 4; `IceKnowledge`); the practice window lists the four and what the next one shows. Team consistency and cohesion start the aim line up to 60% of the way to the real ice. Computer teams count four practice rocks. Still to do: restyle the ice board (`PracticeStones.Build`).
- [ ] **Daily puzzle:** set situations, one shot first, aim line with hit arrows by default, per-puzzle requirements, solvability check, attempts and streak.
- [ ] **Career intro:** alternate takes the injured skip's two rocks in last year's final; a miss still moves on; skippable. Remove the old tutorial. Teach guards and sweeping with tips in the first event.
- [ ] **Story mode, expanded** (user, Nov 30): beyond the intro, story beats through the career (suggested: first week, first club night, qualifying for each championship, season end), tied into the coach pop-up. Outline to agree first; the user approves names and lines.
- [ ] **Main menu:** Career, Daily Puzzle, Options.
- [x] **Season schedule as event assets** (Dec 3): `TournyAsset` events in `Assets/Events`, `TournySelector.schedule` holds the weeks as drag-and-drop slots, the game plays copies. After pulling: open Arena_Selector and run **Hammer Time > Move Events To Assets** once, then save the scene.
- [ ] **Another season** (user, Dec 1; after the full game is in): keep playing after a season, keeping skills, training and equipment, with a new schedule and competition scaled up. High scores stay one season's.
- [ ] **Rival** (user, Dec 1): Jarq Barkley, a clubmate and competitor; skip of the World Championship intro, hurt ankle.
- [ ] **Skill points for the skip only** (user, Dec 1; balance pass): only the skip's stats can be raised with skill points (teammates come from the free-agent market), on a 1-10 scale of steps, each adding 10 to a stat that still balances out of 100. The screen could show ten pips like Training.
- [ ] **Skins games** on the calendar: hammer needs two, the other team steals, otherwise carry over.
- [ ] **Game Center awards:** pick them, create them in App Store Connect, add the code.
- [ ] **Menu notification dots** (built Dec 1; dots sit just after each label): a blue dot on Team, Equipment, Training and Sponsors. It clears when the screen is opened and returns only for something new: a newly affordable training level, a better free agent or piece of gear within reach, a new sponsor or an ended contract (`MenuDot`, `MenuDotRules`; style `Menu Dot.prefab`). The Skip line on the Team screen has its own dot while skill points are unspent, and the Team button re-lights when you earn more.
    - [x] The starter Wooden Handle gave -40 sweep strength and endurance; set to zero (Dec 1).
- [ ] **Club night screen** (built Nov 29, check it; restyle the `ClubRace` object in Tourny_Home_1): +/- in place of the next opponent, and the club championship race under tonight's standings, drawn with the same rows (Nov 30).
- [ ] **No skipped weeks** (built Nov 30, play test): Tallinn moved beside the Club Championship (week 9); Late Season Championship moved to week 18; club nights in weeks 15-18 for anyone without a championship that week. Sit-out cards removed.
- [ ] **Match saving fixes** (Nov 30, check by hand): single knockout games now save between ends; a tie no longer lengthens later games; clubmates in a championship skip your club night.
    - [ ] Extra end shown as a tie after being won (user, Swiss Cup): safeguard added, cause not found. Look for `[Ends]` warnings in the log.
- [ ] **End of draws** (built Nov 30): pools show +/-, the lower panel shows your place and Playoffs or Eliminated.
- [ ] **S key** (built Nov 30, editor and development builds): sims the rest of an event from its screen.
- [ ] **Coach pop-up** (user, Nov 30): after the round-up, every once in a while, the coach tells the player what is going on.
- [ ] **Club race scoring** (built Nov 30): best three nights; count more if players keep missing (`Championships.NightsCounted`). Nothing on screen explains it: coach pop-up.

## 3. Ice

- [x] The in-game ICE button is gone (Dec 1): the read is set from the practice board (Adjust read), and carries into games. The coach prompt for a read that keeps missing went with it.
- [ ] The practice offer, ice board and Adjust read panel fit every screen size.
- [ ] Reads carry across ends, games, seasons and quit-and-resume.
- [ ] AI Reads Ice play test: it should miss early and settle down.
- [ ] Decide: how much ice reading matters; sliders or one-tap "faster / slower, more / less curl" after a shot.
- [ ] Later: ice-reading skill; worn paths.

## 4. Built, needs a play test

- [ ] Timing readout: unswept throws land inside the expected ranges.
- [ ] Hit arrows and warning line; pull-back circles; aim fuzz look on a phone.
- [ ] Training, cohesion, consistency, gear and money-only sponsors over a career.
- [ ] Sweep fatigue; AI sweeper restraint on guards; the 10% sweep boost.
- [ ] Delivery, shooter animation, camera, AI backswing, Game Pace on all three settings.
- [ ] AI takeouts and frozen rocks under the new collisions.
- [ ] Free Guard Zone: chain hits and end-of-end cases.
- [ ] Equipment shop over several weeks (owned items and colours stay).
- [ ] Full EditMode test run inside Unity.

## 5. Decisions waiting

- [ ] Sweep effect only while sweeping, and tap window scaled with pace.
- [ ] Rate the player's team for simulations from the same skill measure the matches use.
- [ ] Tune training and gear prices against weekly income.

## 6. Open findings from the earlier audit

From `AUDIT.md`; not re-checked since the physics rebuild.

- [ ] A-3: negative cash can soft-lock the career screen (dialogue error on game over).
- [ ] B-3: "New career" has no confirmation.
- [ ] S-2: waits in the game loop with no timeout can softlock.
- [ ] S-5: Quick Test ships in release builds.
- [ ] S-6: the high score file can be wiped.
- [ ] S-7, S-11, S-12: teardown errors, per-frame lookups, unchecked lookups.
- [ ] A-6, A-10: calendar progression is fragile; sponsor list may run out in long careers.
- [ ] L-1: a full save every turn (check for hitches on older phones).

## 7. Polish and art

- [ ] Final Tactics and On-Ice training icons; tier art.
- [ ] Broom animations by equipment tier (setup half done).
- [ ] Real-time slide animation needs more frames.

## 8. Release prep (suggested)

- [ ] Remove dead scenes and code: Triple Knockout, old tutorial, cash games, hidden legacy buttons, unused ads package.
- [ ] Release build on a real phone with no tester options: new career to season end.
- [ ] Performance, battery and app size.
- [ ] Version number, release notes, screenshots, privacy answers.
- [ ] Push to GitHub.

## 9. The audits

Each one: read the code, write down findings, fix, then confirm by playing.

1. [ ] Career records, standings and event fields
2. [ ] Money: fees, prizes, sponsors, gear, game over
3. [ ] Saving: quit and resume at every screen; updating from the old version
4. [ ] Match rules and scoring: hammer, extra ends, Free Guard Zone
5. [ ] AI and sweeping
6. [ ] Every screen on a small phone, a large phone and a tablet
7. [ ] Release build and App Store readiness

## Parked

Tutorial branching and menu tutorials (likely replaced by the career intro), a separate AI "tap" shot, flick shot mode (hidden).
