# RPS Arena: Web Game with AI Help Bot

A one-player Rock-Paper-Scissors web game that works with any odd number of moves from 3 to 25. An AI help bot answers questions about the rules, and players can check with HMAC-SHA256 that the computer did not change its move.

Built with C# and ASP.NET Core Minimal APIs as Task 4 of my Itransition .NET internship.

<!-- Add a screenshot: save it as docs/screenshot.png, then uncomment the next line -->
<!-- ![Game screen](docs/screenshot.png) -->

<!-- Add your live link, then uncomment the next line -->
<!-- **Live demo:** https://your-app.onrender.com -->

## Features

- **Custom moves:** add, rename, remove or drag to reorder moves in Settings. The order defines the rules.
- **AI help bot:** ask questions such as "What beats Rock?" or "Is the computer fair?"
- **Works without AI:** a rule-based engine answers if there is no API key or the AI request fails.
- **Provably fair rounds:** the computer commits to its move before the player chooses.
- **Rules table:** shows who beats whom for the current moves.

## Tech stack

| Part | Technology |
|---|---|
| Backend | C#, .NET 11, ASP.NET Core Minimal APIs |
| AI | OpenAI-compatible chat API (default: Groq, Llama 3.3 70B) |
| Security | HMAC-SHA256, cryptographically secure random numbers |
| Storage | In-memory cache (no database) |
| Frontend | HTML, CSS, JavaScript, Bootstrap 5, SortableJS |
| Deployment | Docker |

## How it works

### Game rules

Imagine the moves placed on a circle. Each move beats the half of the other moves just before it and loses to the half just after it. The same move is a draw. This is why the number of moves must be odd.

### Fair play

1. The server picks a random move and creates a new 256-bit secret key.
2. It shows the player `HMAC-SHA256(key, move)` before they choose.
3. After the player chooses, it reveals the move and the key.
4. The player clicks **Verify fairness**, or uses any HMAC-SHA256 calculator, to check that the result matches.

Each round can be played only once and expires after 30 minutes.

### AI help bot

1. The server builds a system prompt from the current moves, including the full list of who beats whom, so the AI does not have to guess the rules.
2. It sends the question to the chat API with a 20-second timeout.
3. If the request fails or no key is set, the rule-based engine answers instead.

Each reply in the chat is labelled "AI answer" or "rule engine".

## Getting started

### Requirements

- [.NET 11 SDK](https://dotnet.microsoft.com/download), or Docker
- Optional: an API key from [Groq](https://console.groq.com) or another OpenAI-compatible provider

### Run locally

```powershell
git clone https://github.com/tamimachy/ITransition.git
cd ITransition/Itransition-Task4
dotnet run --launch-profile http
```

Open <http://localhost:5242>.

To turn on AI answers, set the key in the same terminal before `dotnet run`:

```powershell
# Windows PowerShell
$env:AI_API_KEY = "your-api-key"
```

```bash
# Linux or macOS
export AI_API_KEY="your-api-key"
```

### Run with Docker

```bash
docker build -t rps-arena .
docker run -p 8080:8080 -e PORT=8080 -e AI_API_KEY="your-api-key" rps-arena
```

Open <http://localhost:8080>. Leave out `AI_API_KEY` to use only the rule-based engine.

## Configuration

All settings are optional environment variables. Never commit your API key to the repository.

| Variable | Purpose | Default |
|---|---|---|
| `AI_API_KEY` | Turns on AI answers | Not set (rule engine only) |
| `AI_BASE_URL` | Chat API address | `https://api.groq.com/openai/v1` |
| `AI_MODEL` | Model name | `llama-3.3-70b-versatile` |
| `PORT` | Port to listen on, set by hosts such as Render | Not set |

## API

| Method | Endpoint | Purpose |
|---|---|---|
| `GET` | `/api/names?count=2&exclude=Rock` | Get random names for new moves |
| `POST` | `/api/rounds` | Start a round and get its HMAC |
| `POST` | `/api/rounds/{id}/play` | Play a move and get the result, computer move and key |
| `POST` | `/api/help` | Ask the help bot a question |

**Start a round**

```json
POST /api/rounds
{ "moves": ["Rock", "Paper", "Scissors"] }
```

```json
{ "roundId": "<round id>", "hmac": "<64 hex characters>" }
```

**Play a move** (`move` is the position in the list, starting from 0)

```json
POST /api/rounds/<round id>/play
{ "move": 1 }
```

```json
{
  "playerMove": "Paper",
  "computerMove": "Rock",
  "computerMoveIndex": 0,
  "result": "win",
  "key": "<secret key in hex>",
  "hmac": "<same HMAC as before>"
}
```

**Ask the help bot**

```json
POST /api/help
{ "question": "What beats Rock?", "moves": ["Rock", "Paper", "Scissors"] }
```

```json
{ "answer": "Rock is beaten by: Paper. Pick one of these to win against Rock.", "source": "rules" }
```

`source` is `ai` or `rules`, depending on what produced the answer.

## Project structure

```text
Itransition-Task4/
├── Program.cs            # App setup and API endpoints
├── Game/
│   ├── FairPlay.cs       # Secret key, random move and HMAC
│   ├── HelpBot.cs        # AI request and rule-based fallback
│   ├── MoveSet.cs        # Move validation
│   ├── NameGenerator.cs  # Random move names
│   ├── RoundStore.cs     # Active rounds in memory
│   └── Rules.cs          # Win, lose and draw logic
├── wwwroot/              # HTML, CSS and JavaScript
└── Dockerfile
```

## Author

**Tamima Naznin Chy**: [GitHub](https://github.com/tamimachy) | [LinkedIn](https://www.linkedin.com/in/tamimachy/)
