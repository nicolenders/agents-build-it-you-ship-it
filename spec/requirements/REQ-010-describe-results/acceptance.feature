Feature: Describe the results of an activity

  @REQ-010-AC1 @pending
  Scenario: Add a result
    Given I am signed in as a contributor
    When I add the result "Service desk uses the template" to the activity "Prompt training"
    Then the activity shows the result "Service desk uses the template"

  @REQ-010-AC2 @pending
  Scenario: Newest result first
    Given the activity "Prompt training" has two results with different dates
    When I open it as a viewer
    Then the newer result is shown first

  @REQ-010-AC3 @pending
  Scenario: The text is missing
    Given I am signed in as a contributor
    When I save a result without a text
    Then I see a message at the text
    And the result is not saved
