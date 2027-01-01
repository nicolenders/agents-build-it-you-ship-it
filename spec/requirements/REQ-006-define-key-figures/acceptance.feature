Feature: Define key figures

  @REQ-006-AC1 @pending
  Scenario: Add a key figure
    Given I am signed in as a lead
    When I add the key figure "People trained" with the unit "%", baseline 20 and target 80 to the activity "Prompt training"
    Then the activity shows the key figure "People trained" with baseline 20 and target 80

  @REQ-006-AC2 @pending
  Scenario: Baseline and target are the same
    Given I am signed in as a lead
    When I save a key figure with baseline 50 and target 50
    Then I see a message at the target
    And the key figure is not saved

  @REQ-006-AC3 @pending
  Scenario: A contributor tries to define a key figure
    Given I am signed in as a contributor
    When I try to add a key figure through the API
    Then the API answers that I am not allowed to do this
