<!--
Sync Impact Report
- Version change: unversioned scaffold -> 1.0.0
- Modified principles: none; the scaffold contained no project-specific principles
- Added sections:
  - I. Training-First and Offline Operation
  - II. Layered Architecture and Infrastructure Abstraction
  - III. Security and Authorization by Default
  - IV. Testable Behavior and Regression Protection
  - V. Accessible, Performant, and Maintainable User Experience
  - Technical Constraints and Compatibility
  - Development Workflow and Quality Gates
  - Governance
- Removed sections: none
- Follow-up TODOs:
  - RATIFICATION_DATE: set the original constitution adoption date when known
-->

# ContosoDashboard Constitution

## Core Principles

### I. Training-First and Offline Operation

ContosoDashboard MUST remain a self-contained training application that runs without
external cloud services or internet connectivity for core workflows. Mock authentication,
local persistence, and local file storage are permitted only for this training context and
MUST be identified as non-production mechanisms. Every feature MUST preserve a clear
migration path to production services without changing business logic.

This principle protects the repository's educational purpose and ensures that exercises
remain reproducible on an offline development workstation.

### II. Layered Architecture and Infrastructure Abstraction

The application MUST preserve separation among Models, Data, Services, and Pages or
components. Business rules MUST live in services rather than UI components, and
infrastructure dependencies MUST be accessed through interfaces that support dependency
injection. Data access MUST use Entity Framework Core and repository-specific entities;
storage implementations MUST be swappable without changing business logic or UI behavior.

The layered boundary keeps the code understandable for learners and enables local
implementations to be replaced by cloud implementations as a deliberate migration step.

### III. Security and Authorization by Default

Every protected operation MUST enforce authentication and authorization at the page,
component, endpoint, and service boundary where applicable. Access decisions MUST use the
authenticated user's claims and role policies, and resource access MUST verify ownership,
membership, or an explicit share relationship before returning or changing data. User input,
file names, paths, MIME types, and file sizes MUST be validated; uploaded files MUST be
stored outside web-accessible directories and served only through authorized endpoints.

Security controls are mandatory even when the authentication implementation is mocked for
training. This principle prevents accidental IDOR, path traversal, and unauthorized data
access while making the limitations of the training implementation explicit.

### IV. Testable Behavior and Regression Protection

Behavioral changes MUST be expressed as deterministic, independently testable scenarios
before implementation. Features MUST include tests for
authorization boundaries, validation failures, persistence behavior, and user-visible
workflows affected by the change. Defects MUST gain a regression test before a fix is
accepted when the defect is reproducible. A change MUST NOT be declared complete while its
relevant tests, build, or static checks fail.

Testability provides evidence that learner-facing examples remain understandable and that
security-sensitive behavior does not regress.

### V. Accessible, Performant, and Maintainable User Experience

User-facing workflows MUST use the existing Blazor Server and Bootstrap 5.3 patterns,
provide clear success and error feedback, and remain usable with keyboard navigation and
screen readers. Lists and searches MUST avoid unnecessary queries and MUST meet the
documented response targets for the feature under consideration. New code MUST favor
straightforward, documented solutions over speculative abstractions and MUST preserve
consistent naming, layout, and state-management behavior.

These constraints keep the training application approachable while requiring measurable
quality for interactions that users rely on.

## Technical Constraints and Compatibility

- The application MUST target the framework version declared in
  `ContosoDashboard/ContosoDashboard.csproj`; any framework change MUST include coordinated
  project and documentation updates.
- The application MUST use APIs compatible with the target framework and package versions
  declared by the project. A framework or package upgrade MUST include coordinated project,
  configuration, and documentation updates.
- Database development MUST use SQL Server LocalDB and Entity Framework Core; schema changes
  MUST preserve existing integer keys unless a documented migration requires otherwise.
- Runtime configuration MUST remain local-first. Cloud SDKs and external service clients MUST
  NOT become required dependencies for training workflows.
- The mock authentication and authorization implementation MUST NOT be represented as
  production-ready. Production identity, password, MFA, audit, and session controls MUST be
  documented as future requirements rather than silently omitted.
- Generated or persisted identifiers MUST be safe for their storage model. File paths MUST
  use generated identifiers and MUST NOT incorporate user-supplied names directly.
- Feature-specific performance, data, and security requirements MUST be captured in the
  applicable specification and verified by implementation evidence.

## Development Workflow and Quality Gates

- Every feature MUST begin with a written specification that defines user scenarios,
  acceptance criteria, constraints, and unresolved questions.
- Implementation plans MUST identify affected layers, data changes, security controls,
  migration implications, test coverage, and validation commands before code changes begin.
- Tasks MUST be dependency-ordered and scoped so each task can be reviewed independently.
- Changes MUST preserve existing behavior unless the specification explicitly defines a
  breaking change; breaking changes MUST include migration and rollback guidance.
- Pull requests MUST verify constitutional compliance, relevant tests, build success, and
  documentation updates. Reviewers MUST identify unresolved risks rather than assuming them
  away.
- Documentation MUST match executable behavior, configuration, and the declared target
  framework. Training limitations and known risks MUST remain visible.
- Complexity MUST be justified by a concrete requirement; convenience abstractions without
  a current use case MUST NOT be introduced.

## Governance

This constitution supersedes informal project practices for all specification, planning,
implementation, review, and release decisions. Amendments MUST be proposed in a pull request,
describe the changed principles or sections, identify affected artifacts, and include a
migration plan when existing work is impacted. Amendment approval MUST come from the
repository maintainers.

The constitution uses semantic versioning:

- MAJOR increments for incompatible governance changes or removals or redefinitions of
  principles.
- MINOR increments for new principles, sections, or material expansion of existing guidance.
- PATCH increments for clarifications, wording corrections, or non-semantic refinements.

Every pull request MUST include a compliance review against this constitution. Maintainers
MUST reject changes that violate a non-negotiable rule or require a documented exception with
an owner, expiration, and remediation plan. The constitution MUST be reviewed whenever a
framework, architecture, authentication model, storage model, or release policy changes.

**Version**: 1.0.0 | **Ratified**: TODO(RATIFICATION_DATE): set the original adoption date |
**Last Amended**: 2026-12-15
