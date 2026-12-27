// LR onizleme isin izleyicisi: BVH8 + AVX2, iki is parcacigi. Studyo ve sokak onizlemesi icindir, oyuna girmez.
#include <immintrin.h>
#include <math.h>
#include <stdlib.h>
#include <string.h>
#include <pthread.h>
#include <stdint.h>
typedef struct{float x,y,z;}v3;
static inline v3 V(float x,float y,float z){v3 r={x,y,z};return r;}
static inline v3 add(v3 a,v3 b){return V(a.x+b.x,a.y+b.y,a.z+b.z);}
static inline v3 sub(v3 a,v3 b){return V(a.x-b.x,a.y-b.y,a.z-b.z);}
static inline v3 mul(v3 a,float s){return V(a.x*s,a.y*s,a.z*s);}
static inline v3 had(v3 a,v3 b){return V(a.x*b.x,a.y*b.y,a.z*b.z);}
static inline float dot(v3 a,v3 b){return a.x*b.x+a.y*b.y+a.z*b.z;}
static inline v3 cross(v3 a,v3 b){return V(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);}
static inline v3 nrm(v3 a){float l=sqrtf(dot(a,a))+1e-20f;return mul(a,1.f/l);}
static inline float clampf(float x,float a,float b){return x<a?a:x>b?b:x;}
static inline float maxf(float a,float b){return a>b?a:b;}
static inline float minf(float a,float b){return a<b?a:b;}
// ------------------------------------------------------------------ BVH
typedef struct{__m256 lo[3],hi[3];int child[8];int leaf[8];int valid;int pad[7];}Node8;
typedef struct{__m256 v0[3],e1[3],e2[3];int id[8];}Tri8;
typedef struct{float lo[3],hi[3];int l,r,first,cnt;}B2;
typedef struct{Node8*n;Tri8*t;int nn,nt;}BVH;
typedef struct{B2*n;int nn;int*idx;float*bb;float*c;}Bld;
static void sinir(Bld*b,int f,int n,float*lo,float*hi){for(int k=0;k<3;k++){lo[k]=1e30f;hi[k]=-1e30f;}for(int i=f;i<f+n;i++){float*q=b->bb+6*(size_t)b->idx[i];for(int k=0;k<3;k++){if(q[k]<lo[k])lo[k]=q[k];if(q[k+3]>hi[k])hi[k]=q[k+3];}}}
static float alan(const float*lo,const float*hi){float a=hi[0]-lo[0],b=hi[1]-lo[1],c=hi[2]-lo[2];if(a<0)return 0;return a*b+b*c+c*a;}
static void bolme(Bld*b,int me){
  B2*n=&b->n[me];int f=n->first,c=n->cnt;if(c<=8)return;
  float clo[3]={1e30f,1e30f,1e30f},chi[3]={-1e30f,-1e30f,-1e30f};
  for(int i=f;i<f+c;i++){float*q=b->c+3*(size_t)b->idx[i];for(int k=0;k<3;k++){clo[k]=minf(clo[k],q[k]);chi[k]=maxf(chi[k],q[k]);}}
  enum{NB=16};float best=1e30f;int ax=-1,sp=0;
  for(int k=0;k<3;k++){float w=chi[k]-clo[k];if(w<1e-9f)continue;
    float lo[NB][3],hi[NB][3];int cn[NB]={0};for(int j=0;j<NB;j++)for(int q=0;q<3;q++){lo[j][q]=1e30f;hi[j][q]=-1e30f;}
    for(int i=f;i<f+c;i++){int t=b->idx[i];int j=(int)((b->c[3*(size_t)t+k]-clo[k])/w*NB);if(j>=NB)j=NB-1;if(j<0)j=0;cn[j]++;float*q=b->bb+6*(size_t)t;for(int z=0;z<3;z++){lo[j][z]=minf(lo[j][z],q[z]);hi[j][z]=maxf(hi[j][z],q[z+3]);}}
    float ra[NB];int rc[NB];float l[3]={1e30f,1e30f,1e30f},h[3]={-1e30f,-1e30f,-1e30f};int s=0;
    for(int j=NB-1;j>0;j--){for(int z=0;z<3;z++){l[z]=minf(l[z],lo[j][z]);h[z]=maxf(h[z],hi[j][z]);}s+=cn[j];ra[j]=alan(l,h);rc[j]=s;}
    for(int z=0;z<3;z++){l[z]=1e30f;h[z]=-1e30f;}s=0;
    for(int j=0;j<NB-1;j++){for(int z=0;z<3;z++){l[z]=minf(l[z],lo[j][z]);h[z]=maxf(h[z],hi[j][z]);}s+=cn[j];if(!s||!rc[j+1])continue;float cost=alan(l,h)*((s+7)/8)+ra[j+1]*((rc[j+1]+7)/8);if(cost<best){best=cost;ax=k;sp=j;}}
  }
  int m;
  if(ax<0)m=f+c/2;
  else{float w=chi[ax]-clo[ax];int i=f,j=f+c-1;while(i<=j){int t=b->idx[i];int q=(int)((b->c[3*(size_t)t+ax]-clo[ax])/w*NB);if(q>=NB)q=NB-1;if(q<0)q=0;if(q<=sp)i++;else{b->idx[i]=b->idx[j];b->idx[j]=t;j--;}}m=i;if(m==f||m==f+c)m=f+c/2;}
  int l=b->nn++,r=b->nn++;n=&b->n[me];n->l=l;n->r=r;n->cnt=0;
  b->n[l].first=f;b->n[l].cnt=m-f;b->n[r].first=m;b->n[r].cnt=f+c-m;b->n[l].l=b->n[r].l=-1;
  sinir(b,f,m-f,b->n[l].lo,b->n[l].hi);sinir(b,m,f+c-m,b->n[r].lo,b->n[r].hi);bolme(b,l);bolme(b,r);
}
static int katla(BVH*h,Bld*b,int root,const float*P,const int*T){
  int me=h->nn++;Node8*N=&h->n[me];B2*n=b->n;int ch[8],k=0;
  if(n[root].cnt)ch[k++]=root;else{ch[0]=n[root].l;ch[1]=n[root].r;k=2;
    while(k<8){int bi=-1;float ba=-1;for(int i=0;i<k;i++)if(!n[ch[i]].cnt){float a=alan(n[ch[i]].lo,n[ch[i]].hi);if(a>ba){ba=a;bi=i;}}if(bi<0)break;int c=ch[bi];ch[bi]=n[c].l;ch[k++]=n[c].r;}}
  float lo[3][8],hi[3][8];N->valid=0;
  for(int i=0;i<8;i++){for(int z=0;z<3;z++){lo[z][i]=0;hi[z][i]=0;}N->child[i]=0;N->leaf[i]=0;}
  for(int i=0;i<k;i++){B2*c=&n[ch[i]];N->valid|=1<<i;for(int z=0;z<3;z++){lo[z][i]=c->lo[z]-1e-6f;hi[z][i]=c->hi[z]+1e-6f;}
    if(c->cnt){N->leaf[i]=1;int p=h->nt++;N->child[i]=p;Tri8*t=&h->t[p];float a[9][8];memset(a,0,sizeof a);
      for(int j=0;j<8;j++)t->id[j]=-1;
      for(int j=0;j<c->cnt&&j<8;j++){int id=b->idx[c->first+j];t->id[j]=id;const float*A=P+3*(size_t)T[3*id],*B=P+3*(size_t)T[3*id+1],*C=P+3*(size_t)T[3*id+2];for(int z=0;z<3;z++){a[z][j]=A[z];a[3+z][j]=B[z]-A[z];a[6+z][j]=C[z]-A[z];}}
      for(int z=0;z<3;z++){t->v0[z]=_mm256_loadu_ps(a[z]);t->e1[z]=_mm256_loadu_ps(a[3+z]);t->e2[z]=_mm256_loadu_ps(a[6+z]);}
    }}
  for(int z=0;z<3;z++){N->lo[z]=_mm256_loadu_ps(lo[z]);N->hi[z]=_mm256_loadu_ps(hi[z]);}
  for(int i=0;i<k;i++)if(!n[ch[i]].cnt){int c=katla(h,b,ch[i],P,T);h->n[me].child[i]=c;}
  return me;
}
static void kur(BVH*h,const float*P,const int*T,const int*sec,int m){
  memset(h,0,sizeof*h);if(!m)return;Bld b;b.idx=malloc(sizeof(int)*m);int nmax=2*m+2;b.n=malloc(sizeof(B2)*nmax);
  int mx=0;for(int i=0;i<m;i++)if(sec[i]>mx)mx=sec[i];b.bb=malloc(sizeof(float)*6*(size_t)(mx+1));b.c=malloc(sizeof(float)*3*(size_t)(mx+1));
  for(int i=0;i<m;i++){int t=sec[i];b.idx[i]=t;for(int k=0;k<3;k++){float a=P[3*(size_t)T[3*t]+k],q=P[3*(size_t)T[3*t+1]+k],c=P[3*(size_t)T[3*t+2]+k];float l=minf(a,minf(q,c)),u=maxf(a,maxf(q,c));b.bb[6*(size_t)t+k]=l;b.bb[6*(size_t)t+3+k]=u;b.c[3*(size_t)t+k]=.5f*(l+u);}}
  b.nn=1;b.n[0].first=0;b.n[0].cnt=m;b.n[0].l=-1;sinir(&b,0,m,b.n[0].lo,b.n[0].hi);bolme(&b,0);
  h->n=aligned_alloc(64,sizeof(Node8)*(size_t)(b.nn+1));h->t=aligned_alloc(64,((sizeof(Tri8)*(size_t)(b.nn+1))+63)&~(size_t)63);katla(h,&b,0,P,T);
  free(b.idx);free(b.n);free(b.bb);free(b.c);
}
typedef struct{float t,u,v;int id;}Hit;
static int iz(const BVH*h,v3 o,v3 d,float tmin,Hit*H,int herhangi){
  if(!h->nn)return 0;
  float dx=fabsf(d.x)<1e-12f?1e-12f:d.x,dy=fabsf(d.y)<1e-12f?1e-12f:d.y,dz=fabsf(d.z)<1e-12f?1e-12f:d.z;
  const __m256 O[3]={_mm256_set1_ps(o.x),_mm256_set1_ps(o.y),_mm256_set1_ps(o.z)},D[3]={_mm256_set1_ps(d.x),_mm256_set1_ps(d.y),_mm256_set1_ps(d.z)},I[3]={_mm256_set1_ps(1.f/dx),_mm256_set1_ps(1.f/dy),_mm256_set1_ps(1.f/dz)};
  const __m256 TM=_mm256_set1_ps(tmin),Z=_mm256_setzero_ps(),ONE=_mm256_set1_ps(1.f),EPS=_mm256_set1_ps(1e-14f);
  int st[256];float sd[256];int sl[256];int sp=0;st[0]=0;sd[0]=tmin;sl[0]=0;sp=1;int bul=0;float best=H->t;
  while(sp){sp--;if(sd[sp]>best)continue;
    if(sl[sp]){const Tri8*t=&h->t[st[sp]];
      __m256 px=_mm256_fmsub_ps(D[1],t->e2[2],_mm256_mul_ps(D[2],t->e2[1])),py=_mm256_fmsub_ps(D[2],t->e2[0],_mm256_mul_ps(D[0],t->e2[2])),pz=_mm256_fmsub_ps(D[0],t->e2[1],_mm256_mul_ps(D[1],t->e2[0]));
      __m256 det=_mm256_fmadd_ps(t->e1[0],px,_mm256_fmadd_ps(t->e1[1],py,_mm256_mul_ps(t->e1[2],pz)));
      __m256 ad=_mm256_andnot_ps(_mm256_set1_ps(-0.f),det);__m256 m=_mm256_cmp_ps(ad,EPS,_CMP_GT_OQ);__m256 inv=_mm256_div_ps(ONE,_mm256_blendv_ps(ONE,det,m));
      __m256 tx=_mm256_sub_ps(O[0],t->v0[0]),ty=_mm256_sub_ps(O[1],t->v0[1]),tz=_mm256_sub_ps(O[2],t->v0[2]);
      __m256 u=_mm256_mul_ps(inv,_mm256_fmadd_ps(tx,px,_mm256_fmadd_ps(ty,py,_mm256_mul_ps(tz,pz))));
      __m256 qx=_mm256_fmsub_ps(ty,t->e1[2],_mm256_mul_ps(tz,t->e1[1])),qy=_mm256_fmsub_ps(tz,t->e1[0],_mm256_mul_ps(tx,t->e1[2])),qz=_mm256_fmsub_ps(tx,t->e1[1],_mm256_mul_ps(ty,t->e1[0]));
      __m256 v=_mm256_mul_ps(inv,_mm256_fmadd_ps(D[0],qx,_mm256_fmadd_ps(D[1],qy,_mm256_mul_ps(D[2],qz))));
      __m256 T=_mm256_mul_ps(inv,_mm256_fmadd_ps(t->e2[0],qx,_mm256_fmadd_ps(t->e2[1],qy,_mm256_mul_ps(t->e2[2],qz))));
      m=_mm256_and_ps(m,_mm256_and_ps(_mm256_cmp_ps(u,Z,_CMP_GE_OQ),_mm256_cmp_ps(v,Z,_CMP_GE_OQ)));m=_mm256_and_ps(m,_mm256_cmp_ps(_mm256_add_ps(u,v),ONE,_CMP_LE_OQ));
      m=_mm256_and_ps(m,_mm256_and_ps(_mm256_cmp_ps(T,TM,_CMP_GT_OQ),_mm256_cmp_ps(T,_mm256_set1_ps(best),_CMP_LT_OQ)));
      int k=_mm256_movemask_ps(m);if(k){if(herhangi)return 1;float a[8],b[8],c[8];_mm256_storeu_ps(a,T);_mm256_storeu_ps(b,u);_mm256_storeu_ps(c,v);
        while(k){int i=__builtin_ctz(k);k&=k-1;if(a[i]<best){best=a[i];H->t=a[i];H->u=b[i];H->v=c[i];H->id=t->id[i];bul=1;}}}
      continue;}
    const Node8*n=&h->n[st[sp]];
    __m256 a,b,tn=TM,tf=_mm256_set1_ps(best);
    for(int z=0;z<3;z++){a=_mm256_mul_ps(_mm256_sub_ps(n->lo[z],O[z]),I[z]);b=_mm256_mul_ps(_mm256_sub_ps(n->hi[z],O[z]),I[z]);tn=_mm256_max_ps(tn,_mm256_min_ps(a,b));tf=_mm256_min_ps(tf,_mm256_max_ps(a,b));}
    int k=_mm256_movemask_ps(_mm256_cmp_ps(tn,tf,_CMP_LE_OQ))&n->valid;if(!k)continue;
    float td[8];_mm256_storeu_ps(td,tn);int s0=sp;
    while(k){int i=__builtin_ctz(k);k&=k-1;float q=td[i];int j=sp++;while(j>s0&&sd[j-1]<q){sd[j]=sd[j-1];st[j]=st[j-1];sl[j]=sl[j-1];j--;}sd[j]=q;st[j]=n->child[i];sl[j]=n->leaf[i];}
  }
  return bul;
}
// ------------------------------------------------------------------ sahne
typedef struct{float base[3],metal,rough,cc,emis[3],alpha;int tex,etex,ntex,tur;float bump,pad[3];}Mat;   // tur: 0 normal 1 cam 2 su 3 islak yol
typedef struct{float pos[3],col[3],rng,pad;}Isik;
typedef struct{const float*P,*N,*UV;const int*T,*M;int nv,nt;BVH op,cam;Mat*mat;int nm;const uint8_t*tx;const int*ti;int ntex;const float*env;int ew,eh,el;Isik*is;int ni;}Sahne;
Sahne*sahne_kur(int nv,const float*P,const float*N,const float*UV,int nt,const int*T,const int*M,int nm,const Mat*mat,int ntex,const int*ti,const uint8_t*tx,int ew,int eh,int el,const float*env){
  Sahne*s=calloc(1,sizeof*s);s->P=P;s->N=N;s->UV=UV;s->T=T;s->M=M;s->nv=nv;s->nt=nt;s->nm=nm;s->mat=malloc(sizeof(Mat)*nm);memcpy(s->mat,mat,sizeof(Mat)*nm);s->tx=tx;s->ti=ti;s->ntex=ntex;s->env=env;s->ew=ew;s->eh=eh;s->el=el;
  int*a=malloc(sizeof(int)*nt),*b=malloc(sizeof(int)*nt),na=0,nb=0;for(int i=0;i<nt;i++)if(mat[M[i]].alpha<.999f)b[nb++]=i;else a[na++]=i;
  kur(&s->op,P,T,a,na);kur(&s->cam,P,T,b,nb);free(a);free(b);return s;}
void sahne_isik(Sahne*s,int n,const Isik*i){free(s->is);s->is=malloc(sizeof(Isik)*(n?n:1));memcpy(s->is,i,sizeof(Isik)*n);s->ni=n;}
void sahne_sil(Sahne*s){free(s->op.n);free(s->op.t);free(s->cam.n);free(s->cam.t);free(s->mat);free(s->is);free(s);}
static inline v3 envs(const Sahne*s,v3 d,int l){float u=(atan2f(d.x,d.z)*.15915494f+.5f)*s->ew-.5f,v=acosf(clampf(d.y,-1,1))*.31830989f*s->eh-.5f;v=clampf(v,0,s->eh-1.001f);int j=(int)v;float fv=v-j;float fu=floorf(u);int i=(int)fu;fu=u-fu;int i0=((i%s->ew)+s->ew)%s->ew,i1=(i0+1)%s->ew;
  const float*E=s->env+3*(size_t)s->ew*s->eh*l;const float*a=E+3*(size_t)(j*s->ew+i0),*b=E+3*(size_t)(j*s->ew+i1),*c=E+3*(size_t)((j+1)*s->ew+i0),*e=E+3*(size_t)((j+1)*s->ew+i1);
  float w0=(1-fu)*(1-fv),w1=fu*(1-fv),w2=(1-fu)*fv,w3=fu*fv;return V(a[0]*w0+b[0]*w1+c[0]*w2+e[0]*w3,a[1]*w0+b[1]*w1+c[1]*w2+e[1]*w3,a[2]*w0+b[2]*w1+c[2]*w2+e[2]*w3);}
static v3 env(const Sahne*s,v3 d,float rough){float l=clampf(sqrtf(clampf(rough,0,1))*4.6f,0,s->el-1);int i=(int)l;float f=l-i;v3 a=envs(s,d,i);if(f<1e-3f||i+1>=s->el)return a;return add(mul(a,1-f),mul(envs(s,d,i+1),f));}
static v3 irr(const Sahne*s,v3 n){return add(mul(envs(s,n,s->el-1),1.6f),V(.02f,.02f,.022f));}
static v3 doku(const Sahne*s,int t,float u,float v,float*alfa){const int*q=s->ti+4*t;int w=q[0],h=q[1],ch=q[3];const uint8_t*b=s->tx+(size_t)(uint32_t)q[2];u-=floorf(u);v-=floorf(v);float x=u*w-.5f,y=v*h-.5f;int i=(int)floorf(x),j=(int)floorf(y);float fx=x-i,fy=y-j;int i0=(i+w)%w,i1=(i+1+w)%w,j0=(j+h)%h,j1=(j+1+h)%h;float r[4]={0,0,0,255};
  const uint8_t*a=b+ch*(size_t)(j0*w+i0),*c=b+ch*(size_t)(j0*w+i1),*d=b+ch*(size_t)(j1*w+i0),*e=b+ch*(size_t)(j1*w+i1);for(int k=0;k<ch;k++)r[k]=(a[k]*(1-fx)+c[k]*fx)*(1-fy)+(d[k]*(1-fx)+e[k]*fx)*fy;
  if(alfa)*alfa=r[3]/255.f;for(int k=0;k<3;k++){float z=r[k]/255.f;r[k]=z*z*(z*.305306011f+.682171111f)+z*.012522878f;}return V(r[0],r[1],r[2]);}
static v3 doku_ham(const Sahne*s,int t,float u,float v){const int*q=s->ti+4*t;int w=q[0],h=q[1],ch=q[3];const uint8_t*b=s->tx+(size_t)(uint32_t)q[2];u-=floorf(u);v-=floorf(v);float x=u*w-.5f,y=v*h-.5f;int i=(int)floorf(x),j=(int)floorf(y);float fx=x-i,fy=y-j;int i0=(i+w)%w,i1=(i+1+w)%w,j0=(j+h)%h,j1=(j+1+h)%h;float r[3];
  const uint8_t*a=b+ch*(size_t)(j0*w+i0),*c=b+ch*(size_t)(j0*w+i1),*d=b+ch*(size_t)(j1*w+i0),*e=b+ch*(size_t)(j1*w+i1);for(int k=0;k<3;k++)r[k]=((a[k]*(1-fx)+c[k]*fx)*(1-fy)+(d[k]*(1-fx)+e[k]*fx)*fy)/255.f;return V(r[0],r[1],r[2]);}
typedef struct{v3 p,n,ng;const Mat*m;v3 base,emis;float rough;int arka;}Yuz;
static void yuz(const Sahne*s,const Hit*h,v3 o,v3 d,Yuz*y){const int*t=s->T+3*h->id;float w=1-h->u-h->v;const float*a=s->N+3*(size_t)t[0],*b=s->N+3*(size_t)t[1],*c=s->N+3*(size_t)t[2];
  v3 A=V(s->P[3*(size_t)t[0]],s->P[3*(size_t)t[0]+1],s->P[3*(size_t)t[0]+2]),B=V(s->P[3*(size_t)t[1]],s->P[3*(size_t)t[1]+1],s->P[3*(size_t)t[1]+2]),C=V(s->P[3*(size_t)t[2]],s->P[3*(size_t)t[2]+1],s->P[3*(size_t)t[2]+2]);
  y->p=add(o,mul(d,h->t));v3 g=nrm(cross(sub(B,A),sub(C,A)));y->arka=dot(g,d)>0;if(y->arka)g=mul(g,-1);y->ng=g;
  v3 n=nrm(V(a[0]*w+b[0]*h->u+c[0]*h->v,a[1]*w+b[1]*h->u+c[1]*h->v,a[2]*w+b[2]*h->u+c[2]*h->v));if(dot(n,g)<0)n=mul(n,-1);if(dot(n,d)>-.01f){n=nrm(add(n,mul(d,-dot(n,d)-.02f)));}y->n=n;
  const Mat*m=y->m=&s->mat[s->M[h->id]];y->base=V(m->base[0],m->base[1],m->base[2]);y->emis=V(m->emis[0],m->emis[1],m->emis[2]);y->rough=m->rough;
  if(m->tex>=0||m->etex>=0||m->ntex>=0){const float*q=s->UV+2*(size_t)t[0],*r=s->UV+2*(size_t)t[1],*z=s->UV+2*(size_t)t[2];float u=q[0]*w+r[0]*h->u+z[0]*h->v,v=q[1]*w+r[1]*h->u+z[1]*h->v;if(m->tex>=0)y->base=had(y->base,doku(s,m->tex,u,v,0));if(m->etex>=0)y->emis=had(y->emis,doku(s,m->etex,u,v,0));
    if(m->ntex>=0){v3 e1=sub(B,A),e2=sub(C,A);float du1=r[0]-q[0],dv1=r[1]-q[1],du2=z[0]-q[0],dv2=z[1]-q[1],dt=du1*dv2-du2*dv1;if(fabsf(dt)>1e-14f){float id=1.f/dt;v3 T=mul(sub(mul(e1,dv2),mul(e2,dv1)),id),Bt=mul(sub(mul(e2,du1),mul(e1,du2)),id);T=nrm(sub(T,mul(n,dot(n,T))));Bt=nrm(sub(Bt,mul(n,dot(n,Bt))));v3 k=doku_ham(s,m->ntex,u,v);float nx=(k.x*2-1)*m->bump,ny=(k.y*2-1)*m->bump;y->n=nrm(add(n,add(mul(T,nx),mul(Bt,-ny))));if(m->pad[0]>0)y->rough=clampf(1-k.z*m->pad[0],.03f,1);}}}
}
static inline float rnd(uint32_t*r){*r^=*r<<13;*r^=*r>>17;*r^=*r<<5;return (*r>>8)*(1.f/16777216.f);}
typedef struct{Sahne*s;float eye[3],r[3],u[3],f[3],fl;int W,H,spp,nao;float L[3],key[3],yumusak;int zemin;float *out,*emi;uint8_t*id;float sis[4];float gece;volatile int satir;}Cizim;
static void taban(v3 n,v3*t,v3*b){float s=n.z>=0?1.f:-1.f,a=-1.f/(s+n.z),c=n.x*n.y*a;*t=V(1+s*n.x*n.x*a,s*c,-s*n.x);*b=V(c,s+n.y*n.y*a,-n.y);}
// yansimada gorulen yuzey: ikinci isin atilmadan yaklasik
static v3 basit(const Cizim*c,const Hit*h,v3 o,v3 d,uint32_t*rs){const Sahne*s=c->s;Yuz y;yuz(s,h,o,d,&y);v3 L=V(c->L[0],c->L[1],c->L[2]);float ndl=maxf(dot(y.n,L),0);float me=y.m->metal;v3 E=irr(s,y.n);
  v3 df=had(mul(y.base,1-me),add(mul(E,.75f),mul(V(c->key[0],c->key[1],c->key[2]),ndl*.41f*.7f)));
  for(int i=0;i<s->ni;i++){v3 l=sub(V(s->is[i].pos[0],s->is[i].pos[1],s->is[i].pos[2]),y.p);float d2=dot(l,l),R=s->is[i].rng;if(d2>R*R)continue;float q=1-d2/(R*R);l=mul(l,1/sqrtf(d2));float k=maxf(dot(y.n,l),0)*q*q/(1+d2*.35f);df=add(df,had(mul(y.base,1-me*.6f),mul(V(s->is[i].col[0],s->is[i].col[1],s->is[i].col[2]),k)));}
  v3 R=sub(d,mul(y.n,2*dot(d,y.n)));float fw=powf(1-clampf(-dot(d,y.n),0,1),5);v3 F0=add(mul(V(.04f,.04f,.04f),1-me),mul(y.base,me));v3 sp=had(add(F0,mul(V(.6f,.6f,.6f),fw*.5f)),env(s,R,maxf(y.rough,.12f)));return add(add(df,mul(sp,.8f)),y.emis);}
static v3 zemin_renk(const Cizim*c,v3 p,float*yan){float r2=p.x*p.x+p.z*p.z*.49f;float s=.10f+.26f*expf(-r2/17.6f);*yan=.05f;return V(s,s,s*1.03f);}
static float golge(const Cizim*c,v3 p,v3 n,uint32_t*rs,float u1,float u2){v3 L=V(c->L[0],c->L[1],c->L[2]),t,b;taban(L,&t,&b);float r=c->yumusak*sqrtf(u1),a=6.2831853f*u2;v3 l=nrm(add(L,add(mul(t,r*cosf(a)),mul(b,r*sinf(a)))));Hit h={1e9f};return iz(&c->s->op,add(p,mul(n,2e-3f)),l,1e-4f,&h,1)?0.f:1.f;}
static v3 isiklar(const Cizim*c,const Yuz*y,v3 d,float rough,uint32_t*rs,v3 F0){const Sahne*s=c->s;v3 out=V(0,0,0);if(!s->ni)return out;
  // en etkili birkac isigi sec, golgesini at
  float top=0;static __thread float w[512];int n=s->ni>512?512:s->ni;for(int i=0;i<n;i++){v3 l=sub(V(s->is[i].pos[0],s->is[i].pos[1],s->is[i].pos[2]),y->p);float d2=dot(l,l),R=s->is[i].rng;float q=d2<R*R?1-d2/(R*R):0;float k=q*q/(1+d2*.35f)*(s->is[i].col[0]+s->is[i].col[1]+s->is[i].col[2]);v3 ln=mul(l,1/sqrtf(d2+1e-9f));k*=maxf(dot(y->n,ln),0)+.05f;w[i]=k;top+=k;}
  if(top<=1e-6f)return out;int ns=2;for(int z=0;z<ns;z++){float r=rnd(rs)*top;int i=0;while(i<n-1&&r>w[i]){r-=w[i];i++;}float pdf=w[i]/top;if(pdf<=0)continue;
    v3 lp=V(s->is[i].pos[0]+(rnd(rs)-.5f)*.25f,s->is[i].pos[1]+(rnd(rs)-.5f)*.25f,s->is[i].pos[2]+(rnd(rs)-.5f)*.25f);v3 l=sub(lp,y->p);float d2=dot(l,l),ds=sqrtf(d2);l=mul(l,1/ds);float ndl=dot(y->n,l);if(ndl<=0||dot(l,y->ng)<=0)continue;float R=s->is[i].rng;float q=clampf(1-d2/(R*R),0,1);if(q<=0)continue;
    Hit h={ds-.35f};if(ds>.4f&&iz(&s->op,add(y->p,mul(y->ng,3e-3f)),l,1e-4f,&h,1))continue;
    v3 col=mul(V(s->is[i].col[0],s->is[i].col[1],s->is[i].col[2]),q*q/(1+d2*.35f)*ndl/(pdf*ns));
    v3 H=nrm(sub(l,d));float nh=clampf(dot(y->n,H),0,1),a2=powf(maxf(rough,.06f),4),D=a2/(3.14159f*(nh*nh*(a2-1)+1)*(nh*nh*(a2-1)+1));D=minf(D,60.f);
    out=add(out,add(had(col,mul(y->base,1-y->m->metal)),had(col,mul(F0,D*.25f*3.14159f))));}
  return out;}
static v3 golgele(const Cizim*c,const Hit*h,v3 o,v3 d,uint32_t*rs,int si,v3*em,float r1,float r2){
  const Sahne*s=c->s;Yuz y;yuz(s,h,o,d,&y);const Mat*m=y.m;float me=m->metal;v3 L=V(c->L[0],c->L[1],c->L[2]),K=V(c->key[0],c->key[1],c->key[2]);
  float ndv=clampf(-dot(d,y.n),0,1),fw=powf(1-ndv,5);v3 p=add(y.p,mul(y.ng,1.5e-3f));
  // ortam isigi + ortulme
  v3 t,b;taban(y.n,&t,&b);v3 ort=V(0,0,0);int N=c->nao,tot=c->spp*N;
  if(me<.98f||1){for(int j=0;j<N;j++){float a1=(si*N+j+r1)/tot,a2=r2+.61803399f*(si*N+j);a2-=floorf(a2);float r=sqrtf(a1),q=6.2831853f*a2;v3 w=nrm(add(add(mul(t,r*cosf(q)),mul(b,r*sinf(q))),mul(y.n,sqrtf(maxf(0,1-a1)))));if(dot(w,y.ng)<=0){continue;}
      Hit g={c->gece>0?6.f:3.5f};if(!iz(&s->op,p,w,1e-4f,&g,0)){if(c->zemin==1&&w.y<0&&p.y/-w.y<3.5f){float q_;v3 fr=zemin_renk(c,add(p,mul(w,p.y/-w.y)),&q_);ort=add(ort,mul(had(fr,V(1.1f,1.1f,1.1f)),.55f));}else ort=add(ort,irr(s,w));}
      else{const Mat*q2=&s->mat[s->M[g.id]];float yak=clampf(g.t/3.5f,0,1);v3 bc=V(q2->base[0],q2->base[1],q2->base[2]);ort=add(ort,add(mul(had(bc,irr(s,w)),.22f+.4f*yak),mul(V(q2->emis[0],q2->emis[1],q2->emis[2]),.5f)));}}
    ort=mul(ort,1.f/N);}
  float ndl=maxf(dot(y.n,L),0),vis=0;if(ndl>0&&dot(y.ng,L)>0&&(K.x+K.y+K.z)>1e-4f)vis=golge(c,y.p,y.ng,rs,rnd(rs),rnd(rs));
  v3 F0=add(mul(V(.04f,.04f,.04f),1-me),mul(y.base,me));float gm=maxf(1-y.rough,maxf(F0.x,maxf(F0.y,F0.z)));v3 F=add(F0,mul(sub(V(gm,gm,gm),F0),fw));
  v3 H=nrm(sub(L,d));float nh=clampf(dot(y.n,H),0,1),a2=powf(maxf(y.rough,.04f),4),D=a2/(3.14159f*(nh*nh*(a2-1)+1)*(nh*nh*(a2-1)+1));
  v3 df=had(mul(y.base,1-me),add(ort,mul(K,ndl*vis*.41f)));
  // yansima: puruzluluge gore dagitilmis tek isin
  v3 R=sub(d,mul(y.n,2*dot(d,y.n)));float rr=m->cc>0?.02f:y.rough;if(rr>.08f){float sp=rr*rr*.75f;v3 rt,rb;taban(R,&rt,&rb);float g1=rnd(rs),g2=rnd(rs)*6.2831853f;float q=sp*sqrtf(g1/(1.0001f-g1*.98f));q=minf(q,1.2f);R=nrm(add(R,add(mul(rt,q*cosf(g2)),mul(rb,q*sinf(g2)))));}
  if(dot(R,y.ng)<.005f)R=nrm(add(R,mul(y.ng,.01f-dot(R,y.ng))));
  v3 Es,Ec;Hit g={1e9f};
  if(iz(&s->op,p,R,1e-4f,&g,0)){Es=Ec=basit(c,&g,p,R,rs);}
  else if(c->zemin==1&&R.y<-1e-4f){float q_;v3 fp=add(p,mul(R,p.y/-R.y));v3 fr=zemin_renk(c,fp,&q_);float so=clampf(sqrtf(fp.x*fp.x*.8f+fp.z*fp.z*.12f)/1.1f,.12f,1);Es=Ec=mul(fr,so);}
  else{Es=env(s,R,y.rough);Ec=m->cc>0?env(s,R,.0f):Es;}
  v3 spc=add(had(F,Es),mul(had(F,K),D*ndl*vis*.15f));
  v3 pl=isiklar(c,&y,d,y.rough,rs,F0);
  v3 col;if(m->cc>0){float Fc=(.04f+.96f*fw)*m->cc;float a3=.03f*.03f,Dc=a3/(3.14159f*(nh*nh*(a3-1)+1)*(nh*nh*(a3-1)+1));col=add(mul(add(add(df,spc),pl),1-Fc),mul(add(Ec,mul(K,minf(Dc,80.f)*ndl*vis*.0375f)),Fc));
    if(s->ni){/* vernikte sokak lambasi parlamasi */ for(int i=0;i<s->ni;i++){v3 l=sub(V(s->is[i].pos[0],s->is[i].pos[1],s->is[i].pos[2]),y.p);float d2=dot(l,l),R_=s->is[i].rng*1.6f;if(d2>R_*R_)continue;l=mul(l,1/sqrtf(d2));float k=dot(R,l);if(k>.9985f)col=add(col,mul(V(s->is[i].col[0],s->is[i].col[1],s->is[i].col[2]),Fc*3.f));}}}
  else col=add(add(df,spc),pl);
  *em=add(*em,y.emis);return add(col,y.emis);}
static v3 yol(const Cizim*c,v3 o,v3 d,uint32_t*rs,int si,v3*em,uint8_t*id,float r1,float r2){
  const Sahne*s=c->s;v3 T=V(1,1,1),C=V(0,0,0);Hit h={1e9f};int op=iz(&s->op,o,d,1e-3f,&h,0);float tz=1e9f;if(c->zemin==1&&d.y<-1e-5f)tz=-o.y/d.y;float son=op&&h.t<tz?h.t:tz<1e8f?tz:1e9f;
  // cam katmanlari
  v3 q=o;float gec=1e-3f;for(int k=0;k<5;k++){Hit g={son};if(!iz(&s->cam,o,d,gec,&g,0))break;gec=g.t+2e-3f;Yuz y;yuz(s,&g,o,d,&y);float ndv=clampf(-dot(d,y.n),0,1),F=.04f+.96f*powf(1-ndv,5);F=minf(F,.92f);v3 R=sub(d,mul(y.n,2*dot(d,y.n)));if(dot(R,y.ng)<.002f)R=nrm(add(R,mul(y.ng,.004f-dot(R,y.ng))));Hit r={1e9f};v3 E;v3 p=add(y.p,mul(y.ng,1.5e-3f));if(iz(&s->op,p,R,1e-4f,&r,0))E=basit(c,&r,p,R,rs);else if(c->zemin==1&&R.y<0){float z_;E=zemin_renk(c,add(p,mul(R,p.y/-R.y)),&z_);}else E=env(s,R,0.f);
    C=add(C,had(T,mul(E,F)));const float*bb=y.m->base;float a=clampf(y.m->alpha,0,1);v3 tr=V(1-a*(1-bb[0]),1-a*(1-bb[1]),1-a*(1-bb[2]));T=had(T,mul(tr,(1-F)*.93f));}
  if(op&&h.t<=son){if(id)*id=(uint8_t)(1+s->M[h.id]);v3 e=V(0,0,0);v3 z=golgele(c,&h,o,d,rs,si,&e,r1,r2);*em=add(*em,had(T,e));
    if(c->sis[3]>0){float f=expf(-powf(h.t*c->sis[3],2));z=add(mul(z,f),mul(V(c->sis[0],c->sis[1],c->sis[2]),1-f));}
    return add(C,had(T,z));}
  if(tz<1e8f){v3 p=add(o,mul(d,tz));float yn;v3 b=zemin_renk(c,p,&yn);float vis=golge(c,p,V(0,1,0),rs,rnd(rs),rnd(rs));float ao=0;int N=c->nao;for(int j=0;j<N;j++){float a1=(si*N+j+r1)/(c->spp*N),a2=r2+.61803399f*(si*N+j);a2-=floorf(a2);float r=sqrtf(a1);v3 w=V(r*cosf(6.2831853f*a2),sqrtf(maxf(0,1-a1)),r*sinf(6.2831853f*a2));Hit g={2.5f};if(!iz(&s->op,add(p,V(0,2e-3f,0)),w,1e-4f,&g,0))ao+=1;else ao+=.05f+.25f*clampf(g.t/2.5f,0,1);}ao/=N;
    v3 z=mul(b,ao*(.42f+.58f*vis));float ndv=clampf(-d.y,0,1),F=.02f+.35f*powf(1-ndv,5);v3 R=V(d.x+(rnd(rs)-.5f)*.035f,-d.y,d.z+(rnd(rs)-.5f)*.035f);Hit g={6.f};if(iz(&s->op,add(p,V(0,2e-3f,0)),R,1e-4f,&g,0)){v3 e=basit(c,&g,p,R,rs);z=add(mul(z,1-F),mul(e,F));}
    float ds=tz,f=clampf((ds-14)/18,0,1);v3 bk=mul(add(V(.020f,.021f,.025f),V(.035f,.036f,.039f)),1.f);z=add(mul(z,1-f),mul(bk,f));return add(C,had(T,z));}
  v3 bk;if(c->zemin==1){float k=clampf(1.f-d.y*2.6f,0,1);bk=add(mul(V(.020f,.021f,.025f),1-k),mul(V(.055f,.057f,.064f),k));}else{bk=envs(s,d,0);if(c->sis[3]>0){float f=expf(-powf(maxf(d.y,0)*14.f+.0f,1.f));bk=add(mul(bk,1-f),mul(V(c->sis[0],c->sis[1],c->sis[2]),f));}}
  return add(C,had(T,bk));}
static void*isci(void*a){Cizim*c=a;for(;;){int y=__sync_fetch_and_add(&c->satir,1);if(y>=c->H)break;for(int x=0;x<c->W;x++){uint32_t rs=(uint32_t)(y*73856093u)^(uint32_t)(x*19349663u)^0x9e3779b9u;rs*=2654435761u;if(!rs)rs=1;for(int i=0;i<3;i++)rnd(&rs);float j1=rnd(&rs),j2=rnd(&rs),r1=rnd(&rs),r2=rnd(&rs);v3 C=V(0,0,0),E=V(0,0,0);uint8_t id=0;
      for(int s=0;s<c->spp;s++){float a=j1+s*.7548776662f,b=j2+s*.5698402910f;a-=floorf(a);b-=floorf(b);float px=(x+a-c->W*.5f)/c->fl,py=-(y+b-c->H*.5f)/c->fl;v3 d=nrm(V(c->f[0]+c->r[0]*px+c->u[0]*py,c->f[1]+c->r[1]*px+c->u[1]*py,c->f[2]+c->r[2]*px+c->u[2]*py));v3 e=V(0,0,0);v3 z=yol(c,V(c->eye[0],c->eye[1],c->eye[2]),d,&rs,s,&e,&id,r1,r2);
        z.x=minf(z.x,30);z.y=minf(z.y,30);z.z=minf(z.z,30);C=add(C,z);E=add(E,e);}
      float k=1.f/c->spp;float*o=c->out+3*(size_t)(y*c->W+x),*q=c->emi+3*(size_t)(y*c->W+x);o[0]=C.x*k;o[1]=C.y*k;o[2]=C.z*k;q[0]=E.x*k;q[1]=E.y*k;q[2]=E.z*k;if(c->id)c->id[y*c->W+x]=id;}}return 0;}
void ciz(Sahne*s,const float*kam,float fl,int W,int H,int spp,int nao,const float*L,const float*key,float yumusak,int zemin,const float*sis,float gece,float*out,float*emi,uint8_t*id,int nth){
  Cizim c;memset(&c,0,sizeof c);c.s=s;memcpy(c.eye,kam,12);memcpy(c.r,kam+3,12);memcpy(c.u,kam+6,12);memcpy(c.f,kam+9,12);c.fl=fl;c.W=W;c.H=H;c.spp=spp;c.nao=nao;memcpy(c.L,L,12);memcpy(c.key,key,12);c.yumusak=yumusak;c.zemin=zemin;memcpy(c.sis,sis,16);c.gece=gece;c.out=out;c.emi=emi;c.id=id;c.satir=0;pthread_t t[16];if(nth>16)nth=16;for(int i=0;i<nth;i++)pthread_create(&t[i],0,isci,&c);for(int i=0;i<nth;i++)pthread_join(t[i],0);}
// arka yuzu gorunen (delik) pikselleri say: kapali govde disaridan bakinca arka yuz gostermemeli
int delik(Sahne*s,const float*kam,float fl,int W,int H,uint8_t*out){int n=0;for(int y=0;y<H;y++)for(int x=0;x<W;x++){float px=(x+.5f-W*.5f)/fl,py=-(y+.5f-H*.5f)/fl;v3 d=nrm(V(kam[9]+kam[3]*px+kam[6]*py,kam[10]+kam[4]*px+kam[7]*py,kam[11]+kam[5]*px+kam[8]*py));v3 o=V(kam[0],kam[1],kam[2]);Hit h={1e9f};out[y*W+x]=0;if(iz(&s->op,o,d,1e-3f,&h,0)){Yuz q;yuz(s,&h,o,d,&q);if(q.arka){out[y*W+x]=(uint8_t)(1+s->M[h.id]);n++;}}}return n;}
int isin_id(Sahne*s,const float*o,const float*d,float*t){Hit h={1e9f};if(!iz(&s->op,V(o[0],o[1],o[2]),V(d[0],d[1],d[2]),1e-3f,&h,0))return -1;*t=h.t;return h.id;}
void isin_toplu(Sahne*s,int n,const float*o,const float*d,float*tuv,int*id){for(int i=0;i<n;i++){Hit h={1e9f,0,0,-1};if(!iz(&s->op,V(o[3*i],o[3*i+1],o[3*i+2]),V(d[3*i],d[3*i+1],d[3*i+2]),1e-5f,&h,0))id[i]=-1;else id[i]=h.id;tuv[3*i]=h.t;tuv[3*i+1]=h.u;tuv[3*i+2]=h.v;}}
