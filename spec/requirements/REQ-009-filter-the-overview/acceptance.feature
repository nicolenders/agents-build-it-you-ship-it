Feature: Filter the overview

  @REQ-009-AC1 @pending
  Scenario: See all activities
    Given I am signed in as a viewer
    When I open the overview
    Then every activity shows its stream, state, progress and accountable person

  @REQ-009-AC2 @pending
  Scenario: Combine two filters
    Given I am signed in as a viewer
    When I filter by the stream "Training" and the state "Active"
    Then I see only active activities of the stream "Training"

  @REQ-009-AC3 @pending
  Scenario: Nothing matches
    Given I am signed in as a viewer
    When I choose filters that match no activity
    Then I see "No activity matches"
    When I remove the filters
    Then I see all activities
