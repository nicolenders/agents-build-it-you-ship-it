Feature: Name responsible people

  @REQ-004-AC1 @pending
  Scenario: See who is responsible
    Given I am signed in as a viewer
    When I open the activity "Prompt training"
    Then I see one accountable person
    And I see the contributors

  @REQ-004-AC2 @pending
  Scenario: Hand over an activity
    Given I am signed in as a contributor
    When I make "Tom Beispiel" accountable for the activity "Prompt training"
    Then the activity "Prompt training" shows "Tom Beispiel" as the accountable person

  @REQ-004-AC3 @pending
  Scenario: Nobody is accountable
    Given I am signed in as a contributor
    When I save an activity without an accountable person
    Then I see a message at the accountable person
    And the activity is not saved
