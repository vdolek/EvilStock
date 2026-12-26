# Writing

Applies to every text produced: documentation, AI instructions, code comments, commit messages,
pull requests, comments, issues, chat.

- Say it in the fewest words that still hold.
- Write plain declarative sentences. No metaphors, no aphorisms, no rhetorical structure.
- State what holds, not why; a reason goes only in an ADR and where the text misleads without it.
- No filler: no recaps, no lead-in sentences, no narrating a diff in words.
- Report a verification by its result, not its protocol.
- Never write about how many rounds something took or about what was removed and why.
- No tables of evidence, no pasted SQL, no pasted tool output.
- Comment code in one or two lines, only where the code cannot say it; rationale goes in commits.
- An SDD states a product rule or a product limit, never how the code implements it.
- Code with its comments, `CLAUDE.md`, `.claude/**` and the licence are English. Everything else is
  Czech: documentation, UI strings with no i18n layer, commit messages and every GitHub write.
  Chat follows the user's language.
