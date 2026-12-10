using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.API.Infrastructure;
using RestaurantManagement.API.Models;

namespace RestaurantManagement.API.Controllers;

[Authorize,Route("api/v1/support/tickets")]
public sealed class SupportController(SqlDataAccess db):ApiControllerBase(db)
{
 [HttpGet]
 public async Task<IActionResult> List([FromQuery]int pageNumber=1,[FromQuery]int pageSize=25,[FromQuery]string? status=null)
 {
  var page=Math.Max(1,pageNumber);var size=Math.Clamp(pageSize,1,100);
  var rows=await Db.QueryAsync("""
   SELECT SupportTicketId,Subject,Priority,TicketStatus AS Status,CreatedDate,UpdatedDate
   FROM dbo.SupportTickets WHERE CreatedBy=@UserId AND (RestaurantId=@RestaurantId OR RestaurantId IS NULL)
    AND IsDeleted=0 AND (@Status IS NULL OR TicketStatus=@Status)
   ORDER BY CreatedDate DESC,SupportTicketId DESC OFFSET @Offset ROWS FETCH NEXT @Fetch ROWS ONLY
   """,P("@UserId",CurrentUserId),P("@RestaurantId",CurrentRestaurantId),P("@Status",string.IsNullOrWhiteSpace(status)?null:status.Trim()),P("@Offset",(page-1)*size),P("@Fetch",size+1));
  var more=rows.Count>size;if(more)rows.RemoveAt(size);
  return Success(new {items=rows,pageNumber=page,pageSize=size,hasMore=more});
 }
 [HttpGet("{id:int}")]
 public async Task<IActionResult> Get(int id)
 {
  var rows=await Db.QueryAsync("""
   SELECT SupportTicketId,Subject,Description,Priority,TicketStatus AS Status,CreatedDate,UpdatedDate
   FROM dbo.SupportTickets WHERE SupportTicketId=@Id AND CreatedBy=@UserId
    AND (RestaurantId=@RestaurantId OR RestaurantId IS NULL) AND IsDeleted=0
   """,P("@Id",id),P("@UserId",CurrentUserId),P("@RestaurantId",CurrentRestaurantId));
  return rows.Count==0?NotFound():Success(rows[0]);
 }
 [HttpPost]
 public async Task<IActionResult> Create([FromBody]CreateSupportTicketRequest r)
 {
  if(string.IsNullOrWhiteSpace(r.Subject)||r.Subject.Trim().Length>200||string.IsNullOrWhiteSpace(r.Message)||r.Message.Trim().Length>10000)
   return BadRequest(new {success=false,message="Subject (max 200) and message (max 10,000) are required."});
  var priority=r.Priority?.Trim();
  if(priority is not ("Low" or "Normal" or "High" or "Urgent"))return BadRequest(new {success=false,message="Invalid priority."});
  var rows=await Db.QueryAsync("""
   INSERT dbo.SupportTickets(RestaurantId,Subject,Description,Priority,TicketStatus,CreatedBy,CreatedDate,IsDeleted)
   OUTPUT inserted.SupportTicketId VALUES(@RestaurantId,@Subject,@Description,@Priority,N'Open',@UserId,SYSUTCDATETIME(),0)
   """,P("@RestaurantId",CurrentRestaurantId>0?CurrentRestaurantId:null),P("@Subject",r.Subject.Trim()),P("@Description",r.Message.Trim()),P("@Priority",priority),P("@UserId",CurrentUserId));
  return CreatedResult(new {supportTicketId=Convert.ToInt32(rows[0]["SupportTicketId"])});
 }
 [HttpPut("{id:int}/status")]
 public async Task<IActionResult> UpdateStatus(int id,[FromBody]UpdateStatusRequest r)
 {
  var status=r.Status?.Trim();
  if(status is not ("Open" or "InProgress" or "Resolved" or "Closed"))return BadRequest(new {success=false,message="Invalid ticket status."});
  var count=await Db.ExecuteAsync("""
   UPDATE dbo.SupportTickets SET TicketStatus=@Status,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME()
   WHERE SupportTicketId=@Id AND CreatedBy=@UserId AND (RestaurantId=@RestaurantId OR RestaurantId IS NULL) AND IsDeleted=0
   """,P("@Status",status),P("@UserId",CurrentUserId),P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
  return count==0?NotFound():Success(null,"Support ticket status updated.");
 }
}