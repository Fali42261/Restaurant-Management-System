using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.API.Infrastructure;
using RestaurantManagement.API.Models;

namespace RestaurantManagement.API.Controllers;

[Authorize(Roles="Owner"),Route("api/v1/roles")]
public sealed class RolesController(SqlDataAccess db):ApiControllerBase(db)
{
 [HttpGet] public async Task<IActionResult> List()
 {
  if(CurrentRestaurantId<=0)return BadRequest(new {success=false,message="Select a restaurant first."});
  return Success(await Db.QueryAsync("SELECT RoleId,RoleName,Description,IsSystemRole FROM dbo.Roles WHERE IsDeleted=0 AND (IsSystemRole=1 OR RestaurantId=@RestaurantId) ORDER BY IsSystemRole DESC,RoleName",P("@RestaurantId",CurrentRestaurantId)));
 }
 [HttpGet("{id:int}/permissions")] public async Task<IActionResult> Permissions(int id)
 {
  var exists=await Db.QueryAsync("SELECT RoleId FROM dbo.Roles WHERE RoleId=@Id AND IsDeleted=0 AND (IsSystemRole=1 OR RestaurantId=@RestaurantId)",P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
  if(exists.Count==0)return NotFound();
  return Success(await Db.QueryAsync("""
   SELECT p.PermissionId,p.PermissionCode,p.PermissionName,p.ModuleName,CAST(CASE WHEN rp.RolePermissionId IS NULL THEN 0 ELSE 1 END AS BIT) IsGranted
   FROM dbo.Permissions p LEFT JOIN dbo.RolePermissions rp ON rp.PermissionId=p.PermissionId AND rp.RoleId=@RoleId AND rp.IsDeleted=0
   WHERE p.IsDeleted=0 ORDER BY p.ModuleName,p.PermissionName
   """,P("@RoleId",id)));
 }
 [HttpPost] public async Task<IActionResult> Create([FromBody]CreateRoleRequest r)
 {
  var name=r.RoleName?.Trim();
  if(CurrentRestaurantId<=0)return BadRequest(new {success=false,message="Select a restaurant first."});
  if(string.IsNullOrWhiteSpace(name)||name.Length>60||new[]{"Owner","Manager","Staff","Kitchen","Cashier"}.Contains(name,StringComparer.OrdinalIgnoreCase))
   return BadRequest(new {success=false,message="Enter a custom role name; built-in role names are reserved."});
  var duplicate=await Db.QueryAsync("SELECT RoleId FROM dbo.Roles WHERE RestaurantId=@RestaurantId AND RoleName=@Name AND IsDeleted=0",P("@RestaurantId",CurrentRestaurantId),P("@Name",name));
  if(duplicate.Count>0)return Conflict(new {success=false,message="This role already exists."});
  var rows=await Db.QueryAsync("INSERT dbo.Roles(RestaurantId,RoleName,Description,IsSystemRole,CreatedBy,CreatedDate,IsDeleted) OUTPUT inserted.RoleId VALUES(@RestaurantId,@Name,@Description,0,@UserId,SYSUTCDATETIME(),0)",P("@RestaurantId",CurrentRestaurantId),P("@Name",name),P("@Description",r.Description),P("@UserId",CurrentUserId));
  return CreatedResult(new {roleId=Convert.ToInt32(rows[0]["RoleId"]),roleName=name});
 }
 [HttpPut("{id:int}/permissions")] public async Task<IActionResult> SavePermissions(int id,[FromBody]UpdateRolePermissionsRequest r)
 {
  var role=await Db.QueryAsync("SELECT RoleId FROM dbo.Roles WHERE RoleId=@Id AND RestaurantId=@RestaurantId AND IsSystemRole=0 AND IsDeleted=0",P("@Id",id),P("@RestaurantId",CurrentRestaurantId));
  if(role.Count==0)return NotFound();
  var ids=(r.PermissionIds??[]).Distinct().ToArray();
  if(ids.Length>0){var pars=ids.Select((v,i)=>P("@p"+i,v)).ToArray();var sql="SELECT PermissionId FROM dbo.Permissions WHERE IsDeleted=0 AND PermissionId IN ("+string.Join(",",ids.Select((_,i)=>"@p"+i))+")";if((await Db.QueryAsync(sql,pars)).Count!=ids.Length)return BadRequest(new {success=false,message="Invalid permission selection."});}
  await Db.ExecuteAsync("UPDATE dbo.RolePermissions SET IsDeleted=1,DeletedBy=@UserId,DeletedDate=SYSUTCDATETIME(),UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME() WHERE RoleId=@Id AND IsDeleted=0",P("@Id",id),P("@UserId",CurrentUserId));
  foreach(var pid in ids)await Db.ExecuteAsync("""
   IF EXISTS(SELECT 1 FROM dbo.RolePermissions WHERE RoleId=@RoleId AND PermissionId=@PermissionId)
    UPDATE dbo.RolePermissions SET IsDeleted=0,DeletedBy=NULL,DeletedDate=NULL,UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME() WHERE RoleId=@RoleId AND PermissionId=@PermissionId;
   ELSE INSERT dbo.RolePermissions(RoleId,PermissionId,CreatedBy,CreatedDate,IsDeleted) VALUES(@RoleId,@PermissionId,@UserId,SYSUTCDATETIME(),0);
   """,P("@RoleId",id),P("@PermissionId",pid),P("@UserId",CurrentUserId));
  return Success(null,"Role permissions saved.");
 }
 [HttpDelete("{id:int}")] public async Task<IActionResult> Delete(int id)
 {
  var count=await Db.ExecuteAsync("UPDATE dbo.Roles SET IsDeleted=1,DeletedBy=@UserId,DeletedDate=SYSUTCDATETIME(),UpdatedBy=@UserId,UpdatedDate=SYSUTCDATETIME() WHERE RoleId=@Id AND RestaurantId=@RestaurantId AND IsSystemRole=0 AND IsDeleted=0 AND NOT EXISTS(SELECT 1 FROM dbo.UserRestaurants WHERE RoleId=@Id AND IsDeleted=0)",P("@Id",id),P("@RestaurantId",CurrentRestaurantId),P("@UserId",CurrentUserId));
  return count==0?Conflict(new {success=false,message="Role is in use or cannot be deleted."}):Success(null,"Role deleted.");
 }
}