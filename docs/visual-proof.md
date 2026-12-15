# Visual proof

A pull request that changes a screen carries screenshots of every changed screen, each at the
desktop size (1440×900) and the mobile size (390×844). The images never enter the diff: they live on
the `docs/images` orphan branch under `pull-request/<number>/`.

1. Start the app with the `run-app` skill and sign in with the seed of
   `appsettings.Development.json`.
2. Take the screenshots with Playwright's Chromium into one directory, one `<screen>-desktop.png`
   and one `<screen>-mobile.png` per screen. Data on them is synthetic.
3. Open the pull request, its body without images.
4. From the repository root, push the images and print the Screenshots block:

   ```
   .github/scripts/push-pr-images.sh <number> <directory>
   ```

5. Paste the printed lines verbatim under `## Screenshots`, nothing else in that section. Every URL
   answers 200 and every line renders as an image; otherwise the body is written again.
