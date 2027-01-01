import render_mockups
from gates import has_colour

SVG = '<svg xmlns="http://www.w3.org/2000/svg" width="20" height="10"><rect width="9" height="9" fill="{}"/></svg>'


def test_renders_next_to_the_source(tmp_path):
    folder = tmp_path / "spec/requirements/REQ-007-x/mockups"
    folder.mkdir(parents=True)
    (folder / "grey.svg").write_text(SVG.format("#999999"))
    (folder / "violet.svg").write_text(SVG.format("#9B6FDF"))
    assert render_mockups.main(tmp_path, "REQ-007") == 0
    assert not has_colour((folder / "grey.png").read_bytes())
    assert has_colour((folder / "violet.png").read_bytes())


def test_fails_when_there_is_nothing_to_render(tmp_path):
    assert render_mockups.main(tmp_path, "REQ-999") == 1
