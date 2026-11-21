# San3ty Work Order (WORK_ORDER.md)
*Generated via `elwakeel-manage` based on `docs/SRS.md` (v2.4 Final) & `docs/CLASSES_SPECS.md` (v1.4 Final)*
*Status: All Phases and Architectural Enhancements Completed*

---

## Architecture Principles & Global Constraints
- **Strict Inward Dependency**: Domain (Pure C#) ← Application (Contracts/DTOs) ← Infrastructure (EF/Data) ← Web (MVC/UI).
- **Cycle Ownership**: Every cycle implements an action on an entity end-to-end:
  `ViewModel + Validation` → `Controller GET/POST` → `View` → `Service + Rules` → `Repository / DbContext` → `Unit Tests`.
- **Order of Execution per Task**: DAL → BLL → PL → Test.
- **Repository Pattern**: All database interactions encapsulated in dedicated Repositories (`ITechnicianRepository`, `IBookingRepository`, `IInvoiceRepository`, `IUserRepository`).
- **Validation**: Hybrid model using DataAnnotations for client-side attributes and FluentValidation 11.9.0 for robust server-side business rules.

---

## Cross-Cutting Concerns
- **NFR-08**: Secure Password Hashing (PBKDF2/HMAC-SHA256, 100k iterations). [DONE]
- **NFR-11**: Role-Based Authorization (Admin, Technician, Customer). [DONE]
- **NFR-12**: Audit Log / Tracking critical admin actions. [DONE]
- **NFR-13, NFR-14**: Arabic/English Localization (RTL/LTR) + Responsive Tailwind UI. [DONE]
- **NFR-16**: Clean Architecture, Single Responsibility, Interface Segregation. [DONE]

---

# Phase 1: Foundations & Platform Setup [COMPLETED]
> **Goal**: Establish the base data models, database seeding, shared layouts, and core platform setup.

### Feature 1.1: Platform Foundation & Reference Catalog [COMPLETED]
- **Requirements**: REQ-1.1, REQ-8.6 | **NFRs**: NFR-15, NFR-16 | **Needs**: None
- **Entity**: `Service`, `CommissionSetting`, `Admin`
- **Cycles**:
  - `Cycle 1.1.1: Seed Reference Data (System Setup)` [DONE]
    - Base services, platform commission (15%), seed admin account.

---

# Phase 2: Admin Operations & Governance Portal [COMPLETED]
> **Goal**: Complete the Admin portal end-to-end — technician verification, disputes/complaints resolution, withdrawal approvals, catalog/inspection fee management, and account suspensions.

### Feature 2.1: Admin Dashboard & Overview [COMPLETED]
- **Requirements**: REQ-8.1, REQ-8.4 | **NFRs**: NFR-01, NFR-13 | **Needs**: Feature 1.1
- **Entity**: `Admin`, `Technician`, `Booking`, `Complaint`
- **Cycles**:
  - `Cycle 2.1.1: View Admin Dashboard (Details Platform Metrics)` [DONE]
    - **Tasks**:
      - DAL: Aggregation queries for pending verifications, open complaints, pending withdrawals, active technicians count.
      - BLL: `IAdminDashboardService.GetDashboardMetricsAsync`.
      - PL: `AdminController.Dashboard`, layout setup, KPI cards.
      - Test: Verify metrics aggregation calculations.

### Feature 2.2: Technician Verification & Document Review [COMPLETED]
- **Requirements**: REQ-1.3, REQ-8.1 | **NFRs**: NFR-11 | **Needs**: Feature 2.1
- **Entity**: `Technician`, `TechnicianDocument`
- **Cycles**:
  - `Cycle 2.2.1: List Pending Technicians (List Technicians)` [DONE]
    - **Tasks**:
      - DAL: Query technicians where `VerificationStatus == Pending`.
      - BLL: `IAdminTechnicianService.GetPendingTechniciansAsync`.
      - PL: `AdminController.PendingTechnicians` (List View, filter, pagination).
      - Test: Ensure only pending technicians are listed.
  - `Cycle 2.2.2: Verify / Reject Technician (Edit Technician)` [DONE]
    - **Tasks**:
      - BLL: `IAdminTechnicianService.VerifyTechnicianAsync(techId, isApproved, rejectionReason)`:
        - If approved: `VerificationStatus = Verified`.
        - If rejected: `VerificationStatus = Rejected`, send notification.
      - PL: `AdminController.ReviewTechnician` (Document viewer modal/page, approve/reject POST actions).
      - Test: Transition validation and rejection reason requirement.

### Feature 2.3: Complaints & Dispute Resolution [COMPLETED]
- **Requirements**: REQ-6.4, REQ-8.1, REQ-8.5 | **NFRs**: NFR-11, NFR-12 | **Needs**: Feature 2.1
- **Entity**: `Complaint`, `Booking`, `Technician`, `Customer`
- **Cycles**:
  - `Cycle 2.3.1: List Complaints (List Complaints)` [DONE]
    - **Tasks**:
      - DAL: Query complaints with Customer, Technician, and Booking includes.
      - BLL: `IAdminComplaintService.GetComplaintsAsync(statusFilter)`.
      - PL: `AdminController.Complaints` (Status tabs: Open, UnderReview, Resolved).
      - Test: Verify filtering by status.
  - `Cycle 2.3.2: Resolve Complaint (Edit Complaint)` [DONE]
    - **Tasks**:
      - BLL: `IAdminComplaintService.ResolveComplaintAsync(complaintId, resolutionType, notes)`:
        - Options: FreeReplacementVisit, Refund, SupervisorInspection.
        - Record resolution notes, update status to `Resolved`.
      - PL: `AdminController.ResolveComplaint` (Resolution dialog/form).
      - Test: Verify resolution type validation and status update.

### Feature 2.4: Financial Governance & Withdrawals [COMPLETED]
- **Requirements**: REQ-5.7, REQ-8.1, REQ-8.6 | **NFRs**: NFR-05, NFR-12 | **Needs**: Feature 2.1
- **Entity**: `WithdrawalRequest`, `Wallet`, `CommissionSetting`, `Service`
- **Cycles**:
  - `Cycle 2.4.1: Review Withdrawal Requests (List/Edit WithdrawalRequest)` [DONE]
    - **Tasks**:
      - DAL: Query `WithdrawalRequest` where status is `Pending`.
      - BLL: `IAdminFinancialService.ApproveWithdrawalAsync` / `RejectWithdrawalAsync`:
        - If approved: debit wallet, record transaction, status = `Approved`.
        - If rejected: refund hold, record rejection reason, status = `Rejected`.
      - PL: `AdminController.Withdrawals` (Pending table, action buttons).
      - Test: Insufficient funds check, atomic transaction on approval.
  - `Cycle 2.4.2: Manage Platform Commission & Fees (Edit CommissionSetting/Service)` [DONE]
    - **Tasks**:
      - DAL: Update `CommissionSetting.Rate`, `Service.InspectionFee`.
      - BLL: `IAdminCatalogService.UpdateCommissionRateAsync`, `UpdateInspectionFeeAsync`.
      - PL: `AdminController.PlatformSettings` (Forms for rate & fee edits).
      - Test: Precision test on commission rate updates.

### Feature 2.5: Account Suspension & Penalties [COMPLETED]
- **Requirements**: REQ-5.12, REQ-8.3, REQ-8.5 | **NFRs**: NFR-11 | **Needs**: Feature 2.2, Feature 2.3
- **Entity**: `User`, `Technician`, `Violation`
- **Cycles**:
  - `Cycle 2.5.1: Suspend / Reactivate User (Edit User)` [DONE]
    - **Tasks**:
      - BLL: `IAdminUserService.ToggleAccountStatusAsync(userId, reason)`.
      - PL: `AdminController.Users` (Toggle status modal with reason input).
      - Test: Verify suspended technician excluded from active marketplace.

---

# Phase 3: Core Customer Flow (Search, Booking & On-Site Service) [COMPLETED]
> **Goal**: Complete customer search, discovery, and booking request lifecycle.

### Feature 3.1: Search & Selection (Customer Portal) [COMPLETED]
- `Cycle 3.1.1: Search & Filter Technicians (List Technicians)` [DONE]
- `Cycle 3.1.2: View Technician Public Profile (Details Technician)` [DONE]

### Feature 3.2: Booking Lifecycle & Scheduling [COMPLETED]
- `Cycle 3.2.1: Create Booking Request (Add Booking)` [DONE]
- `Cycle 3.2.2: Accept / Reject Booking (Edit Booking)` [DONE]
- `Cycle 3.2.3: Reschedule Booking (Edit Booking)` [DONE]
- `Cycle 3.2.4: Start Service (Edit Booking)` [DONE]

### Feature 3.3: Extra Cost & Digital Invoicing [COMPLETED]
- `Cycle 3.3.1: Request Extra Cost (Add ExtraCostRequest)` [DONE]
- `Cycle 3.3.2: Customer Approve / Reject Extra Cost (Edit ExtraCostRequest)` [DONE]
- `Cycle 3.3.3: Issue Digital Invoice (Add Invoice)` [DONE]
- `Cycle 3.3.4: Complete & Pay Invoice (Edit Invoice & Booking)` [DONE]

---

# Phase 4: Secondary & Advanced (Customer Reviews, Warranty & AI) [COMPLETED]
> **Goal**: Customer reviews submission, warranty claims, customer complaints, and AI integration.

### Feature 4.1: Customer Post-Service Actions [COMPLETED]
- `Cycle 4.1.1: Submit Review (Add Review)` [DONE]
- `Cycle 4.1.2: File Warranty Request (Add WarrantyRequest)` [DONE]
- `Cycle 4.1.3: File Complaint (Add Complaint)` [DONE]

### Feature 4.2: AI Diagnostics & Chatbot [COMPLETED]
- `Cycle 4.2.1: AI Issue Image Diagnostic (Analyze Image)` [DONE]
- `Cycle 4.2.2: AI Support Bot (Customer Chat)` [DONE]

---

# Phase 5: Architecture Modernization, Validation & Quality Assurance [COMPLETED]
> **Goal**: Clean Architecture refinement, Repository pattern adoption, FluentValidation, and test coverage.

### Feature 5.1: Repository Pattern Migration [COMPLETED]
- `Cycle 5.1.1: Domain Layer Clean-up (Delete BL folder)` [DONE]
- `Cycle 5.1.2: Repository Implementation & DI` [DONE]
  - `TechnicianRepository`, `BookingRepository`, `InvoiceRepository`, `UserRepository`.

### Feature 5.2: FluentValidation 11.9.0 Integration [COMPLETED]
- `Cycle 5.2.1: 19 AbstractValidators for ViewModels` [DONE]
- `Cycle 5.2.2: Controller POST Action Wiring & ModelState Mapping` [DONE]

### Feature 5.3: ViewModel Naming Standardisation [COMPLETED]
- `Cycle 5.3.1: Rename 69 ViewModels (*Vm -> *ViewModel) across 119 files` [DONE]

### Feature 5.4: Test Suite & Documentation [COMPLETED]
- `Cycle 5.4.1: Automated Test Suite (26/26 tests passing, 100%)` [DONE]
- `Cycle 5.4.2: Comprehensive Master Viva Study Guide (PDF & HTML)` [DONE]
