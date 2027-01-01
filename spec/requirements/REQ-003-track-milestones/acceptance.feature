Feature: Track milestones of an activity

  @REQ-003-AC1 @pending
  Scenario: Add a milestone
    Given I am signed in as a contributor
    When I add the milestone "First group trained" to the activity "Prompt training"
    Then the activity shows the milestone "First group trained" with its due date

  @REQ-003-AC2 @pending
  Scenario: Reach a milestone
    Given I am signed in as a contributor
    When I mark the milestone "Material ready" as reached
    Then the milestone "Material ready" shows the date of today

  @REQ-003-AC3 @pending
  Scenario: A milestone is late
    Given the milestone "Pilot finished" was due last week and is not reached
    When I open its activity as a viewer
    Then the milestone "Pilot finished" is marked with the word "Overdue"
