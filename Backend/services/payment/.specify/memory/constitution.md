<!-- 
Sync Impact Report
- Version change: template → 1.0.0
- Added Principles: 
    - I. Domain-Driven Excellence
    - II. Microservice Autonomy & Contracts
    - III. Modular Modularity
    - IV. Defensive & Localized Engineering
    - V. Modern .NET 9 & ABP 9 Standards
- Templates requiring updates:
    - plan-template.md: ✅ updated
    - spec-template.md: ✅ updated
    - tasks-template.md: ✅ updated
-->

# CMIBills Payment Constitution

## Core Principles

### I. Domain-Driven Excellence
Core business logic must reside in the Domain layer (`.Domain`). Application services (`.Application`) act as orchestrators and should contain no business rules. Entities and Value Objects should be rich and encapsulate logic where possible.

### II. Microservice Autonomy & Contracts
Interaction between services is strictly via Contracts (`.Contracts`). No direct references between internal implementations are allowed. Adhere to "API First" by defining DTOs, interfaces, and integration events before implementation.

### III. Modular Modularity
Leverage the ABP modular system to ensure scalability. Every feature should be built as a self-contained module or sub-module. Reuse existing Volo.Abp modules (e.g., Auditing, Multi-tenancy) instead of reinventing infrastructure.

### IV. Defensive & Localized Engineering
All external inputs MUST be validated via `IValidatableObject` or Data Annotations. User-facing messages MUST be localized using ABP's Localization system. Exceptions MUST be properly mapped to localized error codes in the `.Contracts` layer.

### V. Modern .NET 9 & ABP 9 Standards
Utilize C# 13 features (Primary Constructors, Collection Expressions) and .NET 9 performance enhancements. Prefer ABP 9 Minimal APIs for overhead reduction where appropriate. Maintain high test coverage using xUnit and Shouldly.

## Technology Stack & Standards
- **Framework**: ABP Framework 9.x (Commercial)
- **Runtime**: .NET 9
- **Database**: Oracle (via EF Core)
- **Architecture**: Clean Architecture / DDD

## Development Workflow
- **Git Flow**: Feature-based development with mandatory Peer Reviews.
- **CI/CD**: Automated linting, building, and testing on all Pull Requests.

## Governance
- This Constitution is the single source of truth for architectural standards in the CMIBills Payment service.
- All PRs/reviews must verify compliance with these principles.

**Version**: 1.0.0 | **Ratified**: 2026-02-26 | **Last Amended**: 2026-02-26
