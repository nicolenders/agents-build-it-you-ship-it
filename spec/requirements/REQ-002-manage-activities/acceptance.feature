Feature: Manage activities

  @REQ-002-AC1 @pending
  Scenario: Create an activity
    Given I am signed in as a contributor
    When I create the activity "Prompt training for sales"
    Then the list shows the activity "Prompt training for sales"

  @REQ-002-AC2 @pending
  Scenario: Change the progress
    Given I am signed in as a contributor
    When I set the progress of the activity "Prompt training" to 60 percent
    Then the activity "Prompt training" shows a progress of 60 percent

  @REQ-002-AC3 @pending
  Scenario: The end is before the start
    Given I am signed in as a contributor
    When I save an activity that ends before it starts
    Then I see a message at the end date
    And the activity is not saved

  @REQ-002-AC4 @pending
  Scenario: A viewer opens an activity
    Given I am signed in as a viewer
    When I open the activity "Prompt training"
    Then I see its description
    And I see no button to change it
