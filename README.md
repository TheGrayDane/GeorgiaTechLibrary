
# Georgia Tech Library – Marketplace

![CI](https://github.com/TheGrayDane/GeorgiaTechLibrary/actions/workflows/ci.yml/badge.svg)

## Overview

Georgia Tech Library is an academic software development project at
University College of Northern Denmark (UCN).

The project explores the design and implementation of a scalable,
microservice-based marketplace for buying and selling new and used
textbooks.

The project combines two academic disciplines:

- System Integration (SI)
- Development of Large Systems (USS)

## Project Objectives

- Design a scalable microservice architecture.
- Implement asynchronous communication between services.
- Ensure reliable order processing and inventory management.
- Maintain data consistency across distributed services.
- Establish automated quality assurance through CI/CD.
- Explore scalability, availability, and maintainability.

## Planned Architecture

The system is designed around the following components:

- **Order Service** – Order processing and lifecycle management.
- **Warehouse Service** – Inventory management and stock reservation.
- **Notification Service** – Asynchronous seller notifications.
- **Message Broker** – Communication between services.
- **Monitoring** – System health and observability.

## Technology Stack

| Technology | Purpose |
|---|---|
| C# / .NET 11 | Backend development |
| ASP.NET Core | REST APIs |
| RabbitMQ | Asynchronous messaging |
| PostgreSQL | Data persistence |
| Docker | Containerization |
| Docker Compose | Local orchestration |
| GitHub Actions | Continuous Integration |
| GitHub | Version control and collaboration |

## Development Workflow

The project follows a GitHub Flow-based development process.

1. Create a feature branch from `master`.
2. Implement and test changes.
3. Commit and push changes.
4. Create a Pull Request targeting `master`.
5. Pass all required CI checks.
6. Obtain at least one approving code review.
7. Squash and merge the Pull Request.

Direct changes to `master` are intended to be prevented
through repository branch protection rules.

## Continuous Integration

The GitHub Actions pipeline performs the following steps:

- Checkout repository.
- Set up .NET 10 SDK.
- Restore dependencies.
- Build the solution.
- Execute the test command.
- Build the Docker image.

Automated unit and integration tests will be introduced
as the system evolves.

## Project Status

The project is currently under active development.

- [x] Repository initialization
- [x] Initial .NET project setup
- [x] Continuous Integration pipeline
- [x] Branch protection configuration
- [ ] Branch protection verification
- [ ] Microservice architecture implementation
- [ ] Asynchronous messaging
- [ ] Unit testing
- [ ] Integration testing
- [ ] Monitoring and health checks
- [ ] Performance testing
- [ ] Continuous Delivery

## Academic Context

- Institution: University College of Northern Denmark (UCN)
- Programme: Computer Science (Datamatiker)
- Project: Georgia Tech Library – Marketplace
- Semester: Autumn 2026

This repository is an academic project and is not affiliated
with the real Georgia Institute of Technology.
