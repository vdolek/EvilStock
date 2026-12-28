# Writing

Applies to every text produced: documentation, AI instructions, code comments, commit messages,
pull requests, comments, issues, chat.

- Say it in the fewest words that still hold.
- Write plain declarative sentences. No metaphors, no aphorisms, no rhetorical structure.
- State what holds, not why. Give a reason only where the text misleads without it. An ADR states
  its reason, the alternatives and what held before.
- No filler: no recaps, no lead-in sentences, no narrating a diff in words.
- Report a verification by its result: no protocol, no tables of evidence, no pasted SQL or tool
  output.
- Never write about how many rounds something took or about what was removed and why.
- Comment code in one or two lines, only where the code cannot say it. Rationale goes in the
  commit message.
- English: code and configuration with their comments, script output, workflow step names, the AI
  instructions (`CLAUDE.md`, `.claude/**`), the licence, commit messages, pull request and issue
  titles.
- Czech: documentation, `README.md` files, ADRs and UI strings (no i18n layer).
- Czech texts write *image*, *tag*, *lokální*, *instance*, *staging* and *attestation*, not *obraz*,
  *značka*, *místní*, *replika*, *zkušební prostředí* and *potvrzení původu*. An enum in code is
  *enumerace*, not *výčet*.
- Every other GitHub text — a description, a comment, a review — is English, then the same in Czech
  below a `---` line. The Czech part of a description opens with the Czech title as a heading. A
  dependency bot's pull request keeps its own format.
- Chat follows the user's language.
