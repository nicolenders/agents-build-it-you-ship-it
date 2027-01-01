Feature: See a key figure as a chart

  @REQ-008-AC1 @pending
  Scenario: Values over time
    Given the key figure "People trained" has values for three months
    When I open it as a viewer
    Then I see a chart with three bars and the target

  @REQ-008-AC2 @pending
  Scenario: Read the values as a table
    Given the key figure "People trained" has values for three months
    When I open it as a viewer
    Then a table shows the same three values

  @REQ-008-AC3 @pending
  Scenario: No values
    Given the key figure "Ideas tested" has no values
    When I open it as a viewer
    Then I see "No values yet"
