Feature: Switch the language

  @REQ-005-AC1 @pending
  Scenario: Switch to German
    Given I am signed in as a viewer and use English
    When I switch the language to German
    Then the navigation shows "Aktivitäten"
    And the page was not loaded again

  @REQ-005-AC2 @pending
  Scenario: Numbers in German
    Given I am signed in as a viewer and use German
    When I open a key figure with the value 72.5
    Then I see "72,5"

  @REQ-005-AC3 @pending
  Scenario: Entered content stays
    Given I am signed in as a viewer and use English
    When I switch the language to German
    Then the activity "Prompt training" still has the title "Prompt training"
