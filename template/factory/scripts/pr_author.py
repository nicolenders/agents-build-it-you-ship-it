"""Print who opened a pull request in Azure DevOps: an agent, human, or unknown-agent.

Usage in the pipeline: python pr_author.py

The factory writes the ids of its agents into the pipeline variable FACTORY_IDENTITIES, as
name=id;name=id. Everybody else is a person. If all agents share one service principal, its name
is unknown-agent. Only the standard library is used, because this step has a token.
"""

import json
import os
import re
import sys
import urllib.request
from collections.abc import Mapping

NAME = re.compile(r"[a-z][a-z-]{1,40}[a-z]")


def identities(text: str) -> dict[str, str]:
    """Map the id in Azure DevOps to the name of the agent."""
    found = {}
    for entry in filter(None, text.split(";")):
        name, separator, member = entry.partition("=")
        if not separator or not NAME.fullmatch(name) or not member:
            raise ValueError("FACTORY_IDENTITIES is not valid. Run 'connect' in the factory again.")
        found[member.lower()] = name
    if not found:
        raise ValueError("FACTORY_IDENTITIES is empty. Run 'connect' in the factory.")
    return found


def author(creator: str, known: Mapping[str, str]) -> str:
    return known.get(creator.lower(), "human")


def creator(env: Mapping[str, str]) -> str:
    url = (
        f"{env['SYSTEM_COLLECTIONURI']}{env['SYSTEM_TEAMPROJECTID']}/_apis/git/pullRequests/"
        f"{int(env['SYSTEM_PULLREQUEST_PULLREQUESTID'])}?api-version=7.1"
    )
    if not url.startswith("https://"):
        raise ValueError("The address of Azure DevOps has to start with https.")
    request = urllib.request.Request(url, headers={"Authorization": f"Bearer {env['SYSTEM_ACCESSTOKEN']}"})
    with urllib.request.urlopen(request, timeout=30) as response:  # noqa: S310
        return json.load(response)["createdBy"]["id"]


if __name__ == "__main__":
    try:
        print(author(creator(os.environ), identities(os.environ.get("FACTORY_IDENTITIES", ""))))
    except (ValueError, KeyError, OSError) as error:
        sys.exit(f"The author of the pull request is unknown: {error}")
