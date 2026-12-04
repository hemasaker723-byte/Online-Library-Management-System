namespace OLMS.Api.Domain.Enums;

public enum UserRole
{
    Member = 0,
    Librarian = 1
}

public enum BookStatus
{
    Available = 0,
    Borrowed = 1,
    Ready = 2
}

public enum LoanStatus
{
    OnTime = 0,
    Overdue = 1,
    Returned = 2
}

public enum ReservationStatus
{
    Waiting = 0,
    Ready = 1,
    Completed = 2
}

public enum FineStatus
{
    Unpaid = 0,
    Paid = 1
}
