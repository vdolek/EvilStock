# Workflow

- A feature or a larger change is planned before it is built: the plan goes to the owner with
  every question in one set, and the implementation starts on the owner's approval.
- The plan and the implementation are the work of different models.
- A new or changed screen is drawn first, outside the repository; it is built once the owner
  approves the drawing.
- A larger change is a series of pull requests, each based on the branch of the one before. A fix
  lands on the branch of the pull request it belongs to and is merged into the branches above.
- A `/security-review` (`github.md`) runs once over the whole series, when the series is complete.
