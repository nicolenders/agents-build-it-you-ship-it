Feature: Export the results of a year

  @REQ-013-AC1 @pending
  Scenario: Export a year with values
    Given I am signed in as a lead
    And the key figure "People trained" has three values in the year 2026
    When I export the year 2026
    Then the file contains three rows for "People trained"

  @REQ-013-AC2 @pending
  Scenario: The file contains no names of people
    Given I am signed in as a lead
    When I export the year 2026
    Then each row names the activity, the key figure, the unit, the month and the value
    And the file does not contain "Mia Muster"

  @REQ-013-AC3 @pending
  Scenario: The year has no values
    Given I am signed in as a lead
    When I export the year 2024
    Then I see the message "There are no values for 2024"
    And I get no file

  @REQ-013-AC4 @pending
  Scenario: A contributor cannot export
    Given I am signed in as a contributor
    Then I see no button to export a year
    And the API rejects my attempt to export the year 2026
