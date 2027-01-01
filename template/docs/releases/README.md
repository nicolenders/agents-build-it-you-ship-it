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
2. Open **Pipelines > Release > Run pipeline** and enter the version without `v`.
3. The pipeline checks the version again, builds the container image and writes the software bill of materials. The artifact `release` contains all of it with checksums. Azure DevOps deletes old runs after some time, so select **Retain** in the menu of the run.
4. Create the tag `v<version>`, if you accept the version. The summary of the run shows the command. Only now are the requirements shown as released, because the state comes from the tag.

The pipeline pushes the image nowhere, because it has no access to a registry. To use it, load it and push it to yours:

```bash
docker load --input product-0.1.0.tar.gz
az acr login --name YOUR_REGISTRY
docker tag product:0.1.0 YOUR_REGISTRY.azurecr.io/product:0.1.0
docker push YOUR_REGISTRY.azurecr.io/product:0.1.0
```

To go back to an older version, see [`infra/README.md`](../../infra/README.md#go-back-to-an-older-version).
