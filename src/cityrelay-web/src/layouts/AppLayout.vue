<template>
  <el-container class="layout-root">
    <el-aside width="220px" class="layout-aside">
      <div class="layout-logo">城际物流平台</div>
      <el-menu :default-active="activeMenu" router class="layout-menu">
        <el-menu-item index="/">
          <el-icon><HomeFilled /></el-icon>
          <span>工作台</span>
        </el-menu-item>
        <el-menu-item index="/profile">
          <el-icon><User /></el-icon>
          <span>个人资料</span>
        </el-menu-item>
        <el-menu-item index="/driver">
          <el-icon><Avatar /></el-icon>
          <span>司机档案</span>
        </el-menu-item>
        <el-menu-item v-if="auth.isDriver" index="/driver/certificates">
          <el-icon><Postcard /></el-icon>
          <span>司机证件</span>
        </el-menu-item>
        <el-menu-item index="/vehicles">
          <el-icon><Van /></el-icon>
          <span>我的车辆</span>
        </el-menu-item>
        <el-menu-item index="/freights">
          <el-icon><Document /></el-icon>
          <span>我的货源</span>
        </el-menu-item>
        <el-menu-item v-if="auth.isDriver" index="/browse">
          <el-icon><Search /></el-icon>
          <span>货源浏览</span>
        </el-menu-item>
        <el-menu-item index="/files">
          <el-icon><Folder /></el-icon>
          <span>我的文件</span>
        </el-menu-item>
        <el-sub-menu index="/admin">
          <template #title>
            <el-icon><Setting /></el-icon>
            <span>后台管理</span>
          </template>
          <el-menu-item index="/admin/audits">审核管理</el-menu-item>
          <el-menu-item index="/admin/rbac">角色权限</el-menu-item>
          <el-menu-item index="/admin/configs">系统配置</el-menu-item>
          <el-menu-item index="/admin/audit-logs">审计日志</el-menu-item>
        </el-sub-menu>
      </el-menu>
    </el-aside>

    <el-container>
      <el-header class="layout-header">
        <div class="layout-title">{{ pageTitle }}</div>
        <el-dropdown @command="handleCommand">
          <span class="layout-user">
            <el-icon><UserFilled /></el-icon>
            <span>{{ auth.user?.nickname ?? '未登录' }}</span>
            <el-icon><ArrowDown /></el-icon>
          </span>
          <template #dropdown>
            <el-dropdown-menu>
              <el-dropdown-item command="profile">个人资料</el-dropdown-item>
              <el-dropdown-item command="logout" divided>退出登录</el-dropdown-item>
            </el-dropdown-menu>
          </template>
        </el-dropdown>
      </el-header>

      <el-main class="layout-main">
        <router-view />
      </el-main>
    </el-container>
  </el-container>
</template>

<script setup lang="ts">
import { computed, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElMessageBox } from 'element-plus'
import { useAuthStore } from '@/stores/auth'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()

const pageTitle = computed(() => (typeof route.meta.title === 'string' ? route.meta.title : ''))

const activeMenu = computed(() => {
  const path = route.path
  if (path.startsWith('/driver/certificates')) {
    return '/driver/certificates'
  }
  if (path.startsWith('/driver')) {
    return '/driver'
  }
  if (path.startsWith('/vehicles')) {
    return '/vehicles'
  }
  if (path.startsWith('/freights')) {
    return '/freights'
  }
  if (path.startsWith('/browse')) {
    return '/browse'
  }
  return path
})

onMounted(async () => {
  try {
    await auth.loadDriver()
  } catch {
    // 司机档案加载失败不影响页面浏览，具体页面会再次请求。
  }
})

async function handleCommand(command: string): Promise<void> {
  if (command === 'profile') {
    await router.push('/profile')
    return
  }
  if (command === 'logout') {
    try {
      await ElMessageBox.confirm('确认退出登录吗？', '退出登录', { type: 'warning' })
    } catch {
      return
    }
    await auth.logout()
    await router.push('/login')
  }
}
</script>

<style scoped>
.layout-root {
  height: 100vh;
}

.layout-aside {
  background-color: #ffffff;
  border-right: 1px solid var(--cr-border);
  display: flex;
  flex-direction: column;
  overflow-y: auto;
}

.layout-logo {
  height: 56px;
  line-height: 56px;
  padding-left: 20px;
  font-size: 16px;
  font-weight: 600;
  color: var(--cr-text);
  border-bottom: 1px solid var(--cr-border);
}

.layout-menu {
  border-right: none;
  flex: 1;
}

.layout-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  background-color: #ffffff;
  border-bottom: 1px solid var(--cr-border);
  height: 56px;
}

.layout-title {
  font-size: 16px;
  font-weight: 600;
}

.layout-user {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  cursor: pointer;
  color: var(--cr-text-secondary);
  outline: none;
}

.layout-main {
  padding: 20px;
  overflow-y: auto;
}
</style>
