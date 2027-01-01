Feature: See what's new

  @REQ-011-AC1 @pending
  Scenario: Read the newest version
    Given I am signed in as a viewer and use English
    When I open the page "What's new"
    Then I see the newest version first

  @REQ-011-AC2 @pending
  Scenario: Same content as the release notes
    Given the release notes of the newest version name a change
    When I open the page "What's new"
    Then I see the same change
