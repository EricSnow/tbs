I'll check both kinds: the Claude scheduled tasks on your account, and any GitHub Actions workflows in the repo that run on a schedule.

TBS has two Claude scheduled tasks and two GitHub schedules (one Actions workflow and Dependabot). Times are Pacific.

**Claude scheduled tasks** (on your account; both send a push notification to the Claude app when a run finishes):

1. **TBS agent: work agent-ready issues**: every 4 hours at :20 past (00:20, 04:20, 08:20…).
   - **Picks one issue per run:** first an `agent-needs-input` issue you've answered since its question, then one already `agent-work-in-progress`, then the oldest `agent-ready`.
   - **Works it in steps:** it posts or adjusts a plan of about 30-minute steps, opens a draft PR, and does up to about four steps per run. After each step it pushes and ticks it off.
   - **When finished:** it gets CI green, marks the PR ready for review and labels the issue `agent-work-done`.
   - **When it needs you:** it posts questions, each with a recommended answer, and labels the issue `agent-needs-input`.
   - **Never** merges, and never touches issues without an `agent-*` label.
   - **Reports** in a session note on the issue and a status comment on #67.
   - **Last run:** today at 4:20pm, which succeeded but found nothing to pick. Next: 8:20pm.

2. **TBS agent: daily audit**: every night at 1:41am.
   - **Fixes a broken master.** If the last "Build and test" run on master is red, it fixes it on an `audit/fix-build-<date>` PR and marks it ready when green. It never merges.
   - **Files up to 3 new issues** with evidence, a design, a plan, open questions and a size. Each gets the `audit` label and a Bug or Feature type, but no `agent-*` label, so you decide what to queue.
   - **Has a daily focus:**

     | Mon | Tue | Wed | Thu | Fri | Sat | Sun |
     |---|---|---|---|---|---|---|
     | security and upgrades | bugs | tests | refactoring | performance | features | CI and docs |

   - **Avoids repeats:** it checks open and closed issues first, so it doesn't file duplicates or re-propose ideas you rejected.
   - **Reports** in a "Daily audit" comment on #67.
   - **Last run:** today at 1:41am, succeeded. Next: tonight at 1:41am.

**GitHub schedules** (in the repo itself):

3. **Mutation testing** (`.github/workflows/mutation.yml`, #121): Saturdays at 3am, or by hand.
   - It makes small changes to the code of `TBS.Core` and `TBS.AI`, checks that a test fails for each, and uploads the reports. It's a report only, so a low score fails nothing.
   - **Last Saturday (19 December):** the `TBS.AI` part finished in about 11 minutes, but the `TBS.Core` part was cancelled after hitting the 60-minute time limit. So the scheduled run currently gives no Core report. A longer limit or splitting the Core run would fix that.

4. **Dependabot** (`.github/dependabot.yml`, #104): weekly. It checks the GitHub Actions and NuGet packages TBS uses and opens a PR when one has an update; each PR still has to pass "Build and test". It hasn't opened any PRs yet, which suggests nothing needed updating.

Two other workflows run on events rather than a schedule: **CI** ("Build and test", on every PR and every push to master) and **Publish wiki** (on pushes to master that change `wiki/`).
