# Writing

Applies to every text produced: documentation, AI instructions, code comments, commit messages,
pull requests, comments, issues, chat.

- Say it in the fewest words that still hold.
- Write plain declarative sentences. No metaphors, no aphorisms, no rhetorical structure.
- State what holds, not why. Give a reason only where the text misleads without it.
- No filler: no recaps, no lead-in sentences, no narrating a diff in words.
- Report a verification by its result, not its protocol.
- Never write about how many rounds something took or about what was removed and why.
- No tables of evidence, no pasted SQL, no pasted tool output.
- Comment code in one or two lines, only where the code cannot say it; rationale goes in commits.
- An SDD states a product rule or a product limit, never how the code implements it.
- Everything committed and every GitHub write is English; the first comment of a pull request is
  its description in Czech, edited with it. UI strings, `docs/product/vision.md` and `docs/sdd/**`
  are Czech, with no i18n layer. Chat follows the user's language.
