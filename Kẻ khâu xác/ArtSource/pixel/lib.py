import numpy as np,glob,json,os
from PIL import Image,ImageDraw,ImageFont,ImageOps
BP='/mnt/project-files/art-style/pixel/bo-phan/'
def load():return {os.path.basename(p)[:-4]:Image.open(p).convert('RGBA') for p in glob.glob(BP+'*.png')}
P=load()
def recolor(src,dst,base):
    a=np.asarray(P[src]).copy().astype(float);r,g,b=a[...,0],a[...,1],a[...,2];l=(r*.3+g*.59+b*.11)
    skin=(r>150)&(r-b>45)&(r-g>20)
    if src=='boss_scientist_arm_empty':cl=(l>95)
    else:cl=(l>38)&~skin
    ref=np.median(l[cl&(a[...,3]>0)]);k=(l/ref)[...,None]
    n=np.clip(np.array(base)*k,0,255);a[cl]=np.c_[n[cl],a[cl][:,3]];im=Image.fromarray(a.astype('uint8'));im.save(BP+dst+'.png');P[dst]=im
def kind(n):
    for k in('head','torso','arm','leg'):
        if n.startswith(k+'_') or f'_{k}' in n:return k
def spans(im,y):
    xs=np.where(np.asarray(im.getchannel('A'))[y]>0)[0];return xs
def joints(n):
    im=P[n];w,h=im.size;k=kind(n);boss=n.startswith('boss')
    if k=='head':
        y={'mutant_head_brain_sucker':None}.get(n,h-1)
        if y is None:
            a=np.asarray(im.getchannel('A'));wd=[(a[j]>0).sum() for j in range(h)]
            y=max(j for j in range(h) if wd[j]>=12)
        xs=spans(im,y);return dict(neck=[int(round((xs[0]+xs[-1])/2)),int(y)])
    if k=='torso':
        t=spans(im,1);b=spans(im,h-2);s=round(h*(.17));e=round(h*.33);xs=spans(im,e);o=round(h*.14)
        return dict(neck=[int(round((t[0]+t[-1])/2)),round(h*.22)],shoulder_left=[int(xs[0]+o),s],shoulder_right=[int(xs[-1]-o),s],waist=[int(round((b[0]+b[-1])/2)),h-1-round(h*.15)])
    if k=='arm':
        r=max(spans(im,j)[-1] for j in range(2,min(14,h)));return dict(shoulder=[int(r),0])
    t=spans(im,1);return dict(waist=[int(round((t[0]+t[-1])/2)),0])
J={n:joints(n) for n in P if kind(n) and not n.startswith(('gene_','brain_','icon','boss_'))}
J.update(json.load(open(BP+'trum-diem-noi.json')));J.update(json.load(open(BP+'dich-moi-diem-noi.json')))
RED=(214,36,30,255);DK=(110,14,14,255)
def stitch(im,pts):
    for x,y,v in pts:
        for k in(-1,0,1):
            q=(x+k,y) if v else (x,y+k)
            if 0<=q[0]<im.width and 0<=q[1]<im.height:im.putpixel(q,RED if k<1 else DK)
def rot(p,a):
    s=8;q=p.resize((p.width*s,p.height*s),0).rotate(a,0,expand=True);w,h=round(q.width/s),round(q.height/s)
    return q.crop((0,0,w*s,h*s)).resize((w,h),0,box=(0,0,w*s,h*s))
def body(heads,torso,al,ar,leg,sew=False,al2=None):
    """thứ tự vẽ: chân, tay thêm, tay, thân, đầu, chỉ"""
    W=H=240;im=Image.new('RGBA',(W,H));T=P[torso];j=J[torso];tx,ty=W//2-T.width//2,90
    def at(n,p,q,mir=False):
        i=P[n];x=p[0]
        if mir:i=ImageOps.mirror(i);x=i.width-1-x
        im.alpha_composite(i,(tx+q[0]-x,ty+q[1]-p[1]))
    if leg:at(leg,J[leg]['waist'],j['waist'])
    if al2:
        p=P[al2];c=p.height+4;pad=Image.new('RGBA',(2*c,2*c));pad.alpha_composite(p,(c-p.width//2,c-5));L=rot(pad,-130)
        for sd,s in((-1,'shoulder_left'),(1,'shoulder_right')):
            q=L if sd<0 else ImageOps.mirror(L);x=tx+j[s][0]-sd*(-1);im.alpha_composite(q,(x-q.width//2,ty+j[s][1]+7-q.height//2))
    if al:at(al,J[al]['shoulder'],j['shoulder_left'])
    if ar:at(ar,J[ar]['shoulder'],j['shoulder_right'],True)
    im.alpha_composite(T,(tx,ty));nk=j['neck'];seam=[]
    if len(heads)==1:
        h=heads[0];at(h,J[h]['neck'],nk);seam=[tx+nk[0]]
    else:
        for h,sd in((heads[1],1),(heads[0],-1)):
            q=rot(P[h],-10*sd);q=q.crop(q.getbbox());im.alpha_composite(q,(tx+nk[0]+sd*12-q.width//2,ty+nk[1]+4-q.height+1));seam.append(tx+nk[0]+sd*8)
    if sew:
        a=np.asarray(T.getchannel('A'));h=T.height
        for s in seam:stitch(im,[(x,ty+nk[1],False) for x in range(s-5+(len(seam)>1),s+6-(len(seam)>1),2)])
        for y in range(round(h*.24),round(h*.46),2):
            xs=np.where(a[y]>0)[0]
            if al:stitch(im,[(tx+xs[0],ty+y,True)])
            if ar:stitch(im,[(tx+xs[-1],ty+y,True)])
        if leg:
            xs=np.where(a[-2]>0)[0];stitch(im,[(tx+x,ty+h-1,False) for x in range(xs[0]+1,xs[-1],2)])
    return im.crop(im.getbbox())
S='enemy_arm_soldier'
E=dict([('Dân thường',(['enemy_head_civilian'],'enemy_torso_civilian','enemy_arm_civilian','enemy_arm_civilian','enemy_leg_civilian')),
('Cảnh sát',(['enemy_head_police'],'torso_police','enemy_arm_police_bomb','enemy_arm_police_free','enemy_leg_civilian')),
('Thợ săn',(['enemy_head_hunter'],'enemy_torso_hunter','enemy_arm_hunter','enemy_arm_hunter_free','enemy_leg_civilian')),
('Y tá',(['enemy_head_nurse'],'torso_medic','enemy_arm_nurse_syringe','enemy_arm_nurse_free','enemy_leg_civilian')),
('Lính phun lửa',(['enemy_head_flamer'],'enemy_torso_flamer','enemy_arm_flamer','enemy_arm_flamer_free','enemy_leg_soldier')),
('Lính',(['head_soldier'],'torso_soldier',S,'arm_gun','enemy_leg_soldier'))])
M=dict([('Lính cưa',(['head_soldier'],'torso_soldier','arm_saw','arm_gun','enemy_leg_soldier')),
('Kẻ nhai sọ',(['mutant_head_skull_chewer'],'mutant_torso_gown','arm_claw','arm_claw','leg_normal')),
('Kẻ hút não',(['mutant_head_brain_sucker'],'mutant_torso_gown','arm_claw','arm_claw','leg_normal')),
('Lính tiêm',(['head_soldier'],'torso_soldier','mutant_arm_injector',S,'enemy_leg_soldier'))])
BR=json.load(open(BP+'trum-cong-thuc.json'))
def b(n):r=BR['boss_'+n];return ([r['head']],r['torso'],r['arm_left'],r['arm_right'],r['leg'])
BO={t:b(n) for t,n in (('Cảnh sát trưởng','police_chief'),('Giám đốc nhà xác','morgue_director'),('Con đầu đàn','pack_leader'),('Kẻ thả mẫu','releaser'),('Siêu nhân lỗi','failed_superhuman'),('Nhà khoa học','scientist'),('Trận cuối','scientist_final'))}
Zs=[('Đầu chó, thân béo',(['head_dog'],'torso_fat','arm_claw','arm_gun','leg_dog'),{}),('Đầu y tá, chân nhện',(['head_nurse'],'torso_medic','arm_syringe','arm_syringe','leg_spider'),{}),
('Đầu sói, tay vuốt',(['head_wolf'],'torso_beast','arm_talon','arm_talon','leg_dog'),{}),('Trùm đầu, tay đào mộ',(['head_hooded'],'torso_rotting','arm_digger','arm_digger','leg_normal'),{}),
('Đầu nát, chân cột',(['head_crushed'],'torso_thin','arm_hook','arm_rot','leg_pillar'),{}),('Bác sĩ, chân lò xo',(['head_doctor'],'torso_normal','arm_bomb','arm_bomb','leg_spring'),{}),
('Hai đầu, chân rết',(['head_normal','head_wolf'],'torso_police','arm_gun','arm_gun','leg_centipede'),{}),('Đa chi: bốn tay',(['head_soldier'],'torso_soldier','arm_claw','arm_claw','leg_normal'),dict(al2='arm_saw'))]

# mặt khác nhau cho Dân thường và Y tá, chỉ đổi đầu
EV={f'enemy_{k}_{i}':(n,([f'enemy_head_{k}_{i}'],)+E[n][1:]) for k,n in(('civilian','Dân thường'),('nurse','Y tá')) for i in(2,3,4)}

TEN={'enemy_shield':'Lính khiên','enemy_butcher':'Đồ tể','enemy_sniper':'Lính bắn tỉa','enemy_cleaner':'Nhân viên khử trùng','enemy_officer':'Sĩ quan','mutant_bloater':'Xác phình','mutant_spitter':'Kẻ phun axit','mutant_twins':'Song sinh','mutant_regrower':'Kẻ mọc lại','mutant_brood':'Mẹ ấu trùng','mutant_larva':'Ấu trùng','mutant_crawler':'Kẻ trườn'}
MOI={n:([r['head']],r['torso'],r['arm_left'],r['arm_right'],r['leg']) for n,r in json.load(open(BP+'dich-moi-cong-thuc.json')).items()}
