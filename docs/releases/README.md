# Release notes

One file per version and language: `<version>.en.md` and `<version>.de.md`. There is no version yet. If the application has a page with its news, it should show the same files, so that there is only one text.

## Rules

- Write what changes for the user, not what changed in the code.
- End each entry with the requirement: `(REQ-007)`. Both languages name the same requirements in the same order.
- Use only headings, paragraphs and lists with `- `. This way, an application can show them without a Markdown library.
- Add the version to [`CHANGELOG.md`](../../CHANGELOG.md).

Check a version before you merge it:

```bash
python factory/scripts/release.py 0.1.0
```

## Publish

A person does this, no agent and no schedule:

1. Merge the release notes and wait until the checks on `main` are green.
2. Open **Actions > Release > Run workflow** and enter the version without `v`.
3. The workflow checks the version again, builds the container image, writes the software bill of materials and creates the GitHub release with the tag `v<version>`.
4. Run `python factory/scripts/status.py` in the next pull request. Only now are the requirements shown as released, because the state comes from the tag.

To go back to an older version, see [`infra/README.md`](../../infra/README.md#go-back-to-an-older-version).
