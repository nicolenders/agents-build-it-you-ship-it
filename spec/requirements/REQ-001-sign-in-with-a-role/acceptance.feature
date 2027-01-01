Feature: Sign in with a role

  @REQ-001-AC1 @pending
  Scenario: Sign in as a lead
    Given I am not signed in
    When I sign in as "Mia Muster"
    Then I see that I am signed in as "Mia Muster" with the role "Lead"

  @REQ-001-AC2 @pending
  Scenario: Open the application without a sign-in
    Given I am not signed in
    When I open the page "Activities"
    Then I see the sign-in page

  @REQ-001-AC3 @pending
  Scenario: A viewer tries to change an activity
    Given I am signed in as a viewer
    When I try to change an activity through the API
    Then the API answers that I am not allowed to do this

  @REQ-001-AC4 @pending
  Scenario: Production with the demo sign-in
    Given the demo sign-in is switched on
    When the application starts in production
    Then the start fails with a message that names the demo sign-in
