/* A Vulkan layer for the emulated phone only: the phone's graphics are drawn by the server's processor and say so, and Unity passes over a
   processor-drawn Vulkan. This says "a graphics chip in the phone". A development build also names its images for debuggers, and the
   emulator's own driver falls over at the first name (vk_common_SetDebugUtilsObjectNameEXT, run 51218425794): the names go nowhere
   here. It changes nothing else, and it is no part of the app. */
#include <stdint.h>
#include <string.h>
#define OUT __attribute__((visibility("default")))
typedef void (*Fn)(void); typedef Fn (*Gipa)(void*, const char*);
typedef struct Link { struct Link *next; Gipa gipa; } Link;
typedef struct { int32_t type; const void *next; int32_t function; union { Link *link; void *data; } u; } Chain;
typedef struct { char name[256]; uint32_t spec, version; char about[256]; } LayerProps;
static Gipa real; static void *inst;
static void layer(LayerProps *p) { memset(p, 0, sizeof *p); strcpy(p->name, "VK_LAYER_SF_chip"); strcpy(p->about, "says the device is a chip"); p->spec = (1u << 22) | (1u << 12); p->version = 1; }
static void props(void *pd, uint32_t *p) { void (*f)(void*, uint32_t*) = (void*)real(inst, "vkGetPhysicalDeviceProperties"); f(pd, p); if (p[4] == 4) p[4] = 1; }
static void props2(void *pd, char *p)
{
  void (*f)(void*, char*) = (void*)real(inst, "vkGetPhysicalDeviceProperties2");
  if (!f) f = (void*)real(inst, "vkGetPhysicalDeviceProperties2KHR");
  f(pd, p); uint32_t *q = (uint32_t*)(p + 16); if (q[4] == 4) q[4] = 1;
}
static int32_t create(const void *ci, const void *al, void **out)
{
  Chain *c = *(Chain**)((char*)ci + 8);
  while (c && !(c->type == 47 && c->function == 0)) c = (Chain*)c->next;
  if (!c || !c->u.link) return -3;
  real = c->u.link->gipa; c->u.link = c->u.link->next;
  int32_t (*f)(const void*, const void*, void**) = (void*)real(0, "vkCreateInstance");
  int32_t r = f ? f(ci, al, out) : -3; if (r == 0) inst = *out; return r;
}
static int32_t nowhere(void) { return 0; }
OUT int32_t vkEnumerateInstanceLayerProperties(uint32_t *n, LayerProps *p) { if (!p) { *n = 1; return 0; } if (*n < 1) return 5; *n = 1; layer(p); return 0; }
OUT int32_t vkEnumerateInstanceExtensionProperties(const char *name, uint32_t *n, void *p) { (void)name; (void)p; *n = 0; return 0; }
OUT Fn vkGetInstanceProcAddr(void *i, const char *n)
{
  if (!strcmp(n, "vkGetInstanceProcAddr")) return (Fn)vkGetInstanceProcAddr;
  if (!strcmp(n, "vkCreateInstance")) return (Fn)create;
  if (!strcmp(n, "vkEnumerateInstanceLayerProperties")) return (Fn)vkEnumerateInstanceLayerProperties;
  if (!strcmp(n, "vkEnumerateInstanceExtensionProperties")) return (Fn)vkEnumerateInstanceExtensionProperties;
  if (!strcmp(n, "vkGetPhysicalDeviceProperties")) return (Fn)props;
  if (!strcmp(n, "vkGetPhysicalDeviceProperties2") || !strcmp(n, "vkGetPhysicalDeviceProperties2KHR")) return (Fn)props2;
  if (strstr(n, "DebugUtilsObject") || strstr(n, "DebugUtilsLabel")) return (Fn)nowhere;
  return real ? real(i, n) : 0;
}
