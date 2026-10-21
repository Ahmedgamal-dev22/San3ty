namespace San3ty.Domain.Enums;

public enum AccountStatus { Active, Suspended }
public enum VerificationStatus { Pending, Verified, Rejected }
public enum DocumentType { PersonalPhoto, NationalId }
public enum DocReviewStatus { Pending, Accepted, NeedsReupload }
public enum OtpPurpose { Registration, PasswordReset }
public enum SlotType { Available, Blocked }
public enum TimeSlot { Morning, Afternoon, Evening }
public enum BookingStatus { Pending, Accepted, Rejected, Rescheduled, Confirmed, InProgress, Completed, Cancelled }
public enum CancelledBy { Customer, Technician }
public enum MediaType { Image, Video }
public enum ExtraCostStatus { Pending, Approved, Paid, Rejected }
public enum ItemType { InspectionFee, Repair, SparePart, ExtraCost, Other }
public enum InvoicePaymentStatus { Unpaid, Paid }
public enum PaymentType { Deposit, ExtraCost, Balance }
public enum PaymentStatus { Pending, Succeeded, Failed, Refunded, PartiallyRefunded }
public enum RefundReason { CustomerCancelEarly, CustomerCancelLate, TechnicianCancel, ComplaintResolution }
public enum RefundStatus { Pending, Completed, Failed }
public enum TransactionType { DepositPayment, ExtraCostPayment, BalancePayment, Refund, PlatformCommission, TechnicianEarning, CancellationFeeShare, Withdrawal }
public enum WithdrawalStatus { Pending, Approved, Rejected }
public enum WarrantyStatus { Pending, Approved, Rejected, Completed }
public enum ResolutionType { FreeReplacementVisit, Refund, SupervisorInspection }
public enum Severity { Normal, Severe }
public enum ComplaintStatus { Open, UnderReview, Resolved, Rejected }
public enum ViolationType { LateCancellation }
