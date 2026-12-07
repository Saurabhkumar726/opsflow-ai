namespace OpsFlow.Application.Common.Security;

public static class Permissions
{
    public const string UserRead = "User.Read";
    public const string UserCreate = "User.Create";
    public const string UserUpdate = "User.Update";
    public const string UserDelete = "User.Delete";

    public const string TicketRead = "Ticket.Read";
    public const string TicketCreate = "Ticket.Create";
    public const string TicketUpdate = "Ticket.Update";
    public const string TicketAssign = "Ticket.Assign";
    public const string TicketResolve = "Ticket.Resolve";

    public const string WorkflowRead = "Workflow.Read";
    public const string WorkflowManage = "Workflow.Manage";

    public const string KnowledgeRead = "Knowledge.Read";
    public const string KnowledgeManage = "Knowledge.Manage";

    public const string ReportRead = "Report.Read";
    public const string AuditLogRead = "AuditLog.Read";

    public const string AiUse = "AI.Use";
    public const string AiConfigure = "AI.Configure";

    public static readonly IReadOnlyList<string> All =
    [
        UserRead, UserCreate, UserUpdate, UserDelete,
        TicketRead, TicketCreate, TicketUpdate, TicketAssign, TicketResolve,
        WorkflowRead, WorkflowManage,
        KnowledgeRead, KnowledgeManage,
        ReportRead, AuditLogRead,
        AiUse, AiConfigure
    ];
}
