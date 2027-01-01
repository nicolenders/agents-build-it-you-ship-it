"""The name of the author comes from Azure DevOps and not from the work record."""

import pytest

import pr_author

KNOWN = "backend-developer=AAA-1;software-architect=bbb-2"


def test_an_agent_is_recognised_by_its_id():
    assert pr_author.author("aaa-1", pr_author.identities(KNOWN)) == "backend-developer"


def test_everybody_else_is_a_person():
    assert pr_author.author("ccc-3", pr_author.identities(KNOWN)) == "human"


@pytest.mark.parametrize("text", ["", "backend-developer", "backend-developer=", "Not A Name=1"])
def test_a_missing_or_broken_list_never_means_human(text):
    with pytest.raises(ValueError, match="FACTORY_IDENTITIES"):
        pr_author.identities(text)


def test_the_address_has_to_be_encrypted():
    env = {"SYSTEM_COLLECTIONURI": "http://x/", "SYSTEM_TEAMPROJECTID": "p", "SYSTEM_PULLREQUEST_PULLREQUESTID": "1", "SYSTEM_ACCESSTOKEN": "t"}
    with pytest.raises(ValueError, match="https"):
        pr_author.creator(env)
