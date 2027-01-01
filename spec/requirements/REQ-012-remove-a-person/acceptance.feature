Feature: Remove a person who has left

  @REQ-012-AC1 @pending
  Scenario: Remove a person
    Given I am signed in as a lead
    And "Ida Probe" has recorded a value and is accountable for no activity
    When I remove "Ida Probe"
    Then the value shows "Former member"

  @REQ-012-AC2 @pending
  Scenario: The person is still accountable
    Given I am signed in as a lead
    When I remove a person who is accountable for the activity "Prompt training"
    Then I see that the activity "Prompt training" needs another accountable person first

  @REQ-012-AC3 @pending
  Scenario: Values stay
    Given I am signed in as a lead
    And "Ida Probe" has recorded the value 41
    When I remove "Ida Probe"
    Then the value 41 is still shown
