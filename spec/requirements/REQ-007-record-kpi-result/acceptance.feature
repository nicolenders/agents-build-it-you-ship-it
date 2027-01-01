Feature: Record a monthly KPI result

  @REQ-007-AC1 @pending
  Scenario: Save the result of this month
    Given I am signed in as a lead
    And the key figure "People trained" has no value for this month
    When I record 72 for this month
    Then the key figure "People trained" shows 72 % for this month
    And I see the message "Result saved"

  @REQ-007-AC2 @pending
  Scenario: Replace a value
    Given I am signed in as a lead
    And the key figure "People trained" has the value 72 for this month
    When I record 75 for this month
    Then I am asked whether 75 should replace 72
    When I confirm
    Then the key figure "People trained" shows 75 % for this month

  @REQ-007-AC2 @pending
  Scenario: Keep the old value
    Given I am signed in as a lead
    And the key figure "People trained" has the value 72 for this month
    When I record 75 for this month and do not confirm
    Then the key figure "People trained" shows 72 % for this month

  @REQ-007-AC3 @pending
  Scenario: The value is missing
    Given I am signed in as a lead
    When I save the form without a value
    Then I see the message "Enter a number" at the value
    And nothing is saved

  @REQ-007-AC3 @pending
  Scenario: The month is in the future
    Given I am signed in as a lead
    When I record 72 for the next month
    Then I see the message "Choose this month or an earlier one" at the month
    And nothing is saved

  @REQ-007-AC4 @pending
  Scenario: A contributor opens the key figure
    Given I am signed in as a contributor
    When I open the key figure "People trained"
    Then I see its values
    And I see no form to record a result

  @REQ-007-AC4 @pending
  Scenario: A contributor uses the API
    Given I am signed in as a contributor
    When I try to record a value through the API
    Then the API answers that I am not allowed to do this

  @REQ-007-AC5 @pending
  Scenario: Record a result in German
    Given I am signed in as a lead and use German
    When I record "72,5" for this month
    Then the key figure "People trained" shows "72,5 %" for this month
    And I see the message "Ergebnis gespeichert"

  @REQ-007-AC5 @pending
  Scenario: An error in German
    Given I am signed in as a lead and use German
    When I save the form without a value
    Then I see the message "Gib eine Zahl ein" at the value
