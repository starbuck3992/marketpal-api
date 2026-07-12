# Asana Setup — the BE Features board

How the **BE Features** board (workspace `1208874064028379`, project `1216225605049118`) is structured so the AI pipeline (`/feature` → `/tests` → `/review` → `/fe-doc`) can reliably read a feature and hand work back.
Applies to: humans (set this up + write cards) + the coding agent (reads cards).

> The single biggest lever for reliable AI is a **consistent card template**. A card that follows the template below can go straight to `/feature`; a thin card cannot.

---

## 1. Board sections (columns)

These exist on the board (the MCP can't create sections — they were set up once in the UI). Left→right = the pipeline flow. GIDs are what agents pass to `update_tasks` `add_projects: [{project_id, section_id}]` to move a card:

| Section | Section GID | Meaning | Who moves it here |
|---|---|---|---|
| **Backlog** | `1216225605049119` | Idea captured; not yet specced. May be thin. | human |
| **Ready for AI** | `1216250101973562` | Card template fully filled + greenlit to start. `/feature` starts from here. | human |
| **In Progress** | `1216250101973563` | Agent is building on `feature/<slug>`. | human/agent |
| **Blocked / Needs decision** | `1216250101973564` | Agent posted open questions or an architecture proposal; waiting on a human answer. | human/agent |
| **In Review** | `1216250101973565` | Build done + green; `/review` run; fixing findings. | human |
| **FE Handoff** | `1216250101973566` | Backend merged; FE checklist posted to the card; FE dev building. | human/agent |
| **Done** | `1216250101973567` | Merged to `development` + FE done. | human |

Keep it lean — six or seven columns max. "Blocked / Needs decision" is what keeps the human-approval gates visible.

## 2. Card attributes (no custom fields)

**Asana custom fields are NOT available** — the workspace is on the free tier, which can't create them (and the MCP can't create them either). So these attributes live as **plain text at the top of the card description** instead of as structured fields:

| Attribute | Where it goes | Values / use |
|---|---|---|
| **Type** | first line of description, e.g. `Type: Feature` | `Feature` · `Bug` · `Chore` · `Spike` |
| **Layer** | first line of description, e.g. `Layer: Both` | `API` · `FE` · `Both` — tells `/feature` whether an FE doc is needed |
| **Branch** | a card comment once branched | `feature/<slug>` — the agent posts this after branching |
| **PR** | a card comment | PR link |

Convention: open the description with a `Type: … · Layer: …` line (see the alerting cards for the pattern). Status is the **section**, so no separate status field is needed.

---

## 3. Card template (the contract)

Every card that will go to `/feature` MUST have this in its **description**. Copy the [template card](#5-template-card) on the board for each new feature.

```
## Goal
As a <user>, I want <capability> so that <value>.   (one sentence)

## Requirements
- <acceptance criterion — observable, testable>
- <…>

## Data sources
- <FMP endpoint(s), existing tables, or "none / existing data">

## Constraints / non-goals
- <what NOT to do; perf/limits; explicitly out of scope>

## Open questions
- (leave for the AI to fill; you answer in the card comments)
```

Rules:
- **Goal + Requirements are mandatory.** Without them `/feature` will stop and ask.
- **Requirements** are acceptance criteria, not a solution design — describe the *what*, let the architecture gate settle the *how*.
- **Data sources**: name the FMP endpoint or existing table if you know it; "not sure" is fine — the agent will confirm.
- **Open questions** starts empty; `/feature` fills it and posts the questions as a comment for you to answer.

## 4. Worked example (a good card)

**Title:** Add dividend history endpoint
**Type:** Feature · **Layer:** Both

```
## Goal
As an investor, I want a stock's dividend history so that I can judge income reliability.

## Requirements
- GET the last N years of dividends for a ticker (date, amount, currency, yield if available).
- Sorted newest-first; empty list (not 404) when a stock pays no dividends.
- Auth: JWT (same as other /stocks endpoints).

## Data sources
- FMP dividends endpoint (CSV or JSON — confirm which).

## Constraints / non-goals
- No dividend FORECASTS in this card — history only.
- Cap any batch/list request like the other financial endpoints.

## Open questions
-
```

## 5. Template card

The card **[\[TEMPLATE\] Feature — copy me](https://app.asana.com/1/1208874064028379/project/1216225605049118/task/1216249673551820)** exists on the board, pre-filled with the §3 template. Duplicate it for each new feature, retitle, fill it in, move it to **Ready for AI**, then run `/feature <card-url>`.

---

## 6. How the agent uses the board

- **Intake** (`/feature <card-url-or-id>`): reads the card description, parses §3, reads attachments + comments.
- **Clarify**: posts open questions as a **comment** on the card (the MCP can comment, not attach).
- **Progress**: sets the **Branch** field; may move the card / add comments.
- **FE handoff** (`/fe-doc`): moves the card to **FE Handoff** and posts a **"What the FE needs to do" checklist** (Required / No action needed / Optional — the sole facts, not the whole doc) as a comment, pointing to the full reference `.md` in `docs/frontend/`. If Asana file-attach becomes available to the MCP, it also attaches the file.

### Connection
The Asana MCP is authed to the MarketPal workspace (`1208874064028379`) — confirmed working. If it ever returns `Not Authorized`, re-authorize the Asana connector in Claude and grant the MarketPal workspace (MarketPal is an Organization with app controls, so an admin may also need to approve the connector in **Admin console → Apps**).

---

Cross-links: [feature-workflow.md](feature-workflow.md) (the loop) · [README.md](README.md).
