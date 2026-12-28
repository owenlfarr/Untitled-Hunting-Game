#include <dlfcn.h>
#include <string.h>
#include <stdlib.h>
#include <stdio.h>
// Run one engine on a dedicated process-lifetime thread. Include native
// symbols for the two packaged N-API transports loaded from the APK.
__attribute__((visibility("default")))
int ridge_node(const char *script, const char *token, int port) {
    void *lib = dlopen("libnode.so", RTLD_NOW | RTLD_GLOBAL);
    if (!lib) return -1;
    int (*start)(int,char**) = (int (*)(int,char**)) dlsym(lib, "_ZN4node5StartEiPPc");
    if (!start) return -2;
    char num[16];
    snprintf(num, sizeof num, "%d",port);
    const char *args[]={"node",script,token,num};
    char *values[5]={0};
    size_t size = strlen(script)+strlen(token)+strlen(num)+16;
    char *block=calloc(1,size), *p=block;
    if (!block) return -3;
    for(int i=0;i<4;i++){
        values[i]=p;
        size_t n=strlen(args[i])+1;
        memcpy(p,args[i],n);
        p+=n;
    }
    int status = start(4,values);
    free(block);
    return status;
}
