# Prompt feedback: Pi package

## Original prompt
> prepare the zip with the deployable folder for the raspberry pi 5 as always

## Feedback
- "As always" depends on history that isn't written down. The earlier `publish-pi/` output was gone and no doc described the Pi
  recipe, so it had to be inferred from `.gitignore` and the June linux-x64 doc.
  Ask once for a `.claude/skills/pi-package` skill, or a CLAUDE.md section, with the exact steps.
- State what the package must not contain (DB, uploads, logo) and how you deploy it (unzip over vs fresh folder).
  That decides whether leftover dev files are dangerous.

## Better prompt
> Build the Pi 5 deploy zip (self-contained linux-arm64 into publish-pi/, same as last time). It gets unzipped over
> /opt/refugio, so exclude shelter.db and any wwwroot uploads/branding.
