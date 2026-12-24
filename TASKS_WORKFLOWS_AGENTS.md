# Tasks, workflows and agents

What runs by itself for TBS: when, and what it does. Times are Pacific. [`AGENTS.md`](AGENTS.md) has the rules the agents follow; update both when one of them changes.

| What | When | Where it is set up |
|---|---|---|
| [Issue worker](#issue-worker) | every 4 hours, at 20 past (00:20, 04:20...) | Claude scheduled task |
| [Daily audit](#daily-audit) | every night, about 1:40am | Claude scheduled task |
| [Issue refinement](#issue-refinement) | every morning, about 5:10am | Claude scheduled task |
| [Build and test](#github-workflows) | every pull request, and every push to `master` | `.github/workflows/ci.yml` |
| [Publish the wiki](#github-workflows) | pushes to `master` that change `wiki/` | `.github/workflows/wiki.yml` |
| [Mutation testing](#github-workflows) | Saturdays at 3am, or by hand | `.github/workflows/mutation.yml` |
| [Dependabot](#github-workflows) | weekly | `.github/dependabot.yml` |

## Claude scheduled tasks
They run on the maintainer's Claude account, which gets a notification after each run. Each run also posts a comment on [#67 Agent status](https://github.com/EricSnow/tbs/issues/67). None of them ever merges.

### Issue worker
Works the issues labelled `agent-ready`, one per run.
* **Picks** an issue it asked about and has an answer to (`agent-needs-input`), or one it has started (`agent-work-in-progress`), or the oldest `agent-ready` one. It skips issues that are blocked by an open issue, and works sub-issues rather than their parent.
* **Works in steps** of about 30 minutes, up to about four per run: it posts a plan, opens a draft pull request, and pushes and ticks off each step.
* **When it is done,** CI is green, the pull request is ready for review, and the issue is labelled `agent-work-done`.
* **When it needs a decision,** it asks on the issue, with a recommended answer to each question, and labels it `agent-needs-input`. Answer in a comment; the next run goes on from there.

To queue an issue, label it `agent-ready`.

### Daily audit
* **Fixes `master`** when its last build is red, in a pull request from an `audit/fix-build-<date>` branch.
* **Files up to 3 new issues,** each with evidence, a design, a plan, open questions and a size. They get the `audit` label but no `agent-*` label, so a person decides what to queue.
* **Looks at one thing a day:**

  | Mon | Tue | Wed | Thu | Fri | Sat | Sun |
  |---|---|---|---|---|---|---|
  | security and upgrades | bugs | tests | refactoring | performance | features | CI and docs |

### Issue refinement
* **Merges duplicates:** it moves what is missing into the issue it keeps, and closes the other. A comment says what moved where.
* **Splits issues that are too big** for one pull request into sub-issues, in order.
* **Leaves alone** issues that are being worked on, and every pull request.

## GitHub workflows
* **Build and test** builds everything, runs the tests, and checks the coverage of the game logic and the update notes. See "Code coverage" in [`INSTALL.md`](INSTALL.md).
* **Publish the wiki** copies `wiki/` to the [wiki](https://github.com/EricSnow/tbs/wiki). Edits made on the wiki website are overwritten.
* **Mutation testing** makes small changes to `TBS.Core` and `TBS.AI` and checks that a test fails for each. It is a report: a low score fails nothing. See "Mutation testing" in [`INSTALL.md`](INSTALL.md).
* **Dependabot** opens a pull request when a GitHub Action or NuGet package has an update.
