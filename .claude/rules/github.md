# GitHub

- Never push to `master`. Work goes through a pull request from a branch.
- A comment waits for an answer when its author is the owner, `vdolek`. Every other comment does
  not.
- Commit every logical unit that stands on its own, `add` and `commit` in one call; push every
  commit as it is made.
- A behaviour change in a category `tests.md` names carries a test; docs change in the code's
  commit.
- A pull request is one topic, opened ready for review. The body fills
  `.github/pull_request_template.md`; a changed screen carries desktop and mobile screenshots per
  `docs/visual-proof.md`. Title and description match the diff.
- An issue fills its matching `.github/ISSUE_TEMPLATE/` file; its front matter is title and labels.
- The full gate is CI on GitHub; locally runs `dotnet r ci` or the check of the change.
- A pull request that changes behaviour goes to the owner only reviewed with `/code-review`; one
  that touches authentication, the isolation of users' data, secrets, uploaded files or an
  external source also with `/security-review`. Findings are fixed first; a comment filling
  `.github/code_review_template.md` records it.
- An agent's pull request carries exactly one state label: `agent-in-progress` (an agent works on
  it), `agent-done` (waiting for the owner) or `waiting-for-agent` (waiting for an agent). Adding
  one removes the others. Every session adds `agent-in-progress` before it works on the pull
  request and, when it finishes, `agent-done`, or `waiting-for-agent` where CI is red. `ci-failed`
  marks a red CI run beside the state.
- Never merge and never resolve a review conversation. The owner does both.
- No real holdings, amounts, account numbers or wallet addresses anywhere; examples are synthetic.
