namespace PharmacyProjectGRA.Domain.Constants;

public static class SupplyOrderStatuses
{
    public const string Submitted = "Submitted";
    public const string Accepted = "Accepted";
    public const string Preparing = "Preparing";
    public const string ReadyForDispatch = "ReadyForDispatch";
    public const string OutForDelivery = "OutForDelivery";
    public const string Delivered = "Delivered";
    public const string PartiallyDelivered = "PartiallyDelivered";
    public const string Rejected = "Rejected";
    public const string Cancelled = "Cancelled";
}

public static class ShipmentStatuses
{
    public const string Created = "Created";
    public const string Assigned = "Assigned";
    public const string Loading = "Loading";
    public const string OutForDelivery = "OutForDelivery";
    public const string Arrived = "Arrived";
    public const string Delivered = "Delivered";
    public const string PartiallyDelivered = "PartiallyDelivered";
    public const string Failed = "Failed";
    public const string Returned = "Returned";
}

public static class SupplyReturnStatuses
{
    public const string Requested = "Requested";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    public const string Collected = "Collected";
    public const string Completed = "Completed";
}

public static class MedicineRecallStatuses
{
    public const string Active = "Active";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";
}

public static class SupplyInvoiceStatuses
{
    public const string Draft = "Draft";
    public const string Issued = "Issued";
    public const string PartiallyPaid = "PartiallyPaid";
    public const string Paid = "Paid";
    public const string Overdue = "Overdue";
    public const string Cancelled = "Cancelled";
}

public static class SupplyPaymentStatuses
{
    public const string Unpaid = "Unpaid";
    public const string PartiallyPaid = "PartiallyPaid";
    public const string Paid = "Paid";
    public const string Refunded = "Refunded";
}

public static class SupplyPaymentMethods
{
    public const string CashOnDelivery = "CashOnDelivery";
    public const string BankTransfer = "BankTransfer";
    public const string Credit = "Credit";
}
