# GitHub

- Never push to `master`. Work goes through a pull request from a `claude/` branch.
- Commit every logical unit that stands on its own; push every commit as it is made. Documentation
  changes in the commit of what it describes.
- A pull request is one topic, opened ready for review. The body fills
  `.github/pull_request_template.md`. Title and description match the diff.
- Work beyond one topic or too large to review in one piece always ends as a series of stacked pull
  requests, each based on the branch of the one before and handed over together in merge order.
- A review fix folds into the commit it fixes, on the branch of the pull request it belongs to, and
  is pushed with `--force-with-lease`; the branches above are rebased onto it. A fix that stands on
  its own is its own commit.
- The full gate is CI on GitHub; locally runs only the check of the change.
- A pull request that changes behaviour, an AI instruction included, goes to the owner only reviewed
  with `/code-review high`, a rework on its own diff with `/code-review medium`.
- It also gets `/security-review` where it touches a workflow, a script, a hook, the image, the
  deployment, a secret or an area the project's own rules name; a series gets it once, over the
  whole series.
- The review of a changed AI instruction also answers whether the instruction is needed.
- Findings are fixed first. A comment filling `.github/code_review_template.md` records what the
  reviews changed.
- An agent's open pull request carries exactly one state label: `agent-in-progress` (an agent works
  on it), `agent-done` (waiting for the owner) or `waiting-for-agent` (waiting for an agent). Every
  session sets `agent-in-progress` before it works on the pull request and, when it finishes,
  `agent-done`, or `waiting-for-agent` where work remains or CI is red. Setting one removes the
  others. `ci-failed` stands beside the state; a workflow sets and removes it.
- An issue an agent works on carries the state label until its pull request exists; then the label
  moves to the pull request. An issue that ends without one gets `agent-done`.
- A comment waits for an answer only when its author is the owner, `vdolek`.
- Never merge, never approve and never resolve a review conversation. The owner does all three.
- No secret and no real personal data anywhere; examples are synthetic.
