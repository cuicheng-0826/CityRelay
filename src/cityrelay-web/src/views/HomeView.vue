<template>
  <div class="page-container">
    <div class="page-card">
      <h3>欢迎，{{ auth.user?.nickname ?? '用户' }}</h3>
      <el-descriptions :column="2" border>
        <el-descriptions-item label="用户编号">
          {{ auth.profile?.userNo ?? '-' }}
        </el-descriptions-item>
        <el-descriptions-item label="账户状态">
          {{ labelOf(UserStatusLabels, auth.profile?.userStatus) }}
        </el-descriptions-item>
        <el-descriptions-item label="司机档案">
          <template v-if="auth.driver">
            {{ auth.driver.driverNo }}（{{ labelOf(DriverStatusLabels, auth.driver.driverStatus) }}）
          </template>
          <template v-else>
            <span class="muted">未建立</span>
          </template>
        </el-descriptions-item>
        <el-descriptions-item label="司机审核状态">
          {{ auth.driver ? labelOf(DriverAuditStatusLabels, auth.driver.auditStatus) : '-' }}
        </el-descriptions-item>
      </el-descriptions>
    </div>

    <div v-if="auth.driver" class="page-card">
      <h3>报价资格</h3>
      <el-alert
        :type="qualification?.isQualified ? 'success' : 'warning'"
        :closable="false"
        :title="qualification?.isQualified ? '当前满足报价资格' : '当前不满足报价资格'"
      />
      <ul v-if="qualification && qualification.checks.length" class="qualification-list">
        <li v-for="item in qualification.checks" :key="item.code">
          <el-tag :type="item.passed ? 'success' : 'danger'" size="small">
            {{ item.passed ? '通过' : '未通过' }}
          </el-tag>
          <span class="qualification-name">{{ item.name }}</span>
          <span class="muted">{{ item.message }}</span>
        </li>
      </ul>
    </div>

    <div class="page-card">
      <h3>快捷入口</h3>
      <el-space wrap>
        <el-button type="primary" @click="router.push('/freights/new')">发布货源</el-button>
        <el-button @click="router.push('/freights')">我的货源</el-button>
        <el-button @click="router.push('/vehicles')">我的车辆</el-button>
        <el-button @click="router.push('/driver')">司机档案</el-button>
        <el-button v-if="auth.driver" @click="router.push('/browse')">浏览货源</el-button>
        <el-button @click="router.push('/files')">我的文件</el-button>
      </el-space>
    </div>
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { getDriverQualificationApi } from '@/api'
import type { DriverQualificationDto } from '@/types/models'
import {
  DriverAuditStatusLabels,
  DriverStatusLabels,
  UserStatusLabels,
  labelOf
} from '@/types/enums'

const router = useRouter()
const auth = useAuthStore()
const qualification = ref<DriverQualificationDto | null>(null)

onMounted(async () => {
  await Promise.all([
    auth.loadProfile().catch(() => undefined),
    auth.loadDriver(true).catch(() => undefined)
  ])
  if (auth.driver) {
    qualification.value = await getDriverQualificationApi().catch(() => null)
  }
})
</script>

<style scoped>
.qualification-list {
  list-style: none;
  margin: 16px 0 0;
  padding: 0;
}

.qualification-list li {
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 4px 0;
}

.qualification-name {
  min-width: 120px;
}
</style>
