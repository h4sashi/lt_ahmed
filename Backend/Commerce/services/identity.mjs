import { AppError, requireThat, publicId, upstream } from './core.mjs';
export class Identity {
 constructor(config,request=upstream) { this.config=config; this.request=request; }
 async playfab(path,body) {
  requireThat(/^[a-zA-Z0-9]+$/.test(this.config.titleId||''),'playfab_not_configured',503);
  const result=await this.request(`https://${this.config.titleId}.playfabapi.com/${path}`,{
   method:'POST',headers:{'Content-Type':'application/json','X-SecretKey':this.config.secret},body:JSON.stringify(body)});
  requireThat(result.code===200&&result.data,'playfab_identity_rejected',401);
  return result.data;
 }
 async authenticate(ticket) {
  requireThat(typeof ticket==='string'&&ticket.length>=8&&ticket.length<=8192,'session_required',401);
  const data=await this.playfab('Server/AuthenticateSessionTicket',{SessionTicket:ticket});
  requireThat(data.IsSessionTicketExpired===false&&data.UserInfo?.PlayFabId,'session_expired_or_invalid',401);
  const player=data.UserInfo;
  requireThat(player.TitleInfo?.TitlePlayerAccount?.Id,'player_entity_missing',409);
  return {playfabId:player.PlayFabId,entityId:player.TitleInfo.TitlePlayerAccount.Id,publicId:player.TitleInfo.DisplayName||null,createdAt:player.TitleInfo.Created??player.Created};
 }
 async recipient(value,lookup) {
  const id=publicId(value);
  const playfabId=await lookup(id);
  requireThat(playfabId,'player_not_found',404);
  const checked=await this.playfab('Server/GetUserAccountInfo',{PlayFabId:playfabId});
  const player=checked.UserInfo;
  requireThat(player?.PlayFabId===playfabId&&player.TitleInfo?.TitlePlayerAccount?.Id&&player.TitleInfo?.DisplayName?.toLowerCase()===id,'player_not_found',404);
  return {playfabId:player.PlayFabId,entityId:player.TitleInfo.TitlePlayerAccount.Id,publicId:player.TitleInfo.DisplayName,createdAt:player.TitleInfo.Created??player.Created};
 }
}
