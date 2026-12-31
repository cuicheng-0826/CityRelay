<template>
  <div class="page-container">
    <div v-if="loading" class="page-card empty-tip">加载中…</div>

    <template v-else>
      <div v-if="!auth.driver" class="page-card">
        <h3>建立司机档案</h3>
        <el-alert
          type="info"
          :closable="false"
          title="尚未建立司机档案。填写司机姓名后即可建立档案，同一用户只能有一份司机档案。"
        />
        <el-form :inline="true" style="margin-top: 16px" @submit.prevent>
          <el-form-item label="司机姓名">
            <el-input v-model="createName" placeholder="请输入司机姓名" maxlength="50" clearable />
          </el-form-item>
          <el-form-item>
            <el-button type="primary" :loading="creating" @click="createDriver">建立档案</el-button>
          </el-form-item>
        </el-form>
      </div>

      <template v-else>
        <div class="page-card">
          <div class="page-header">
            <h3>司机档案</h3>
            <el-space>
              <el-button @click="openEditDialog">修改姓名</el-button>
              <el-button
                v-if="canSubmitAudit"
                type="primary"
                :loading="submittingAudit"
                @click="submitAudit"
              >
                提交审核
              </el-button>
              <el-button
                v-if="canCancel"
                type="danger"
                :loading="changingStatus"
                @click="cancelDriver"
              >
                注销档案
              </el-button>
            </el-space>
          </div>

          <el-descriptions :column="2" border>
            <el-descriptions-item label="司机编号">
              {{ auth.driver.driverNo }}
            </el-descriptions-item>
            <el-descriptions-item label="司机姓名">
              {{ auth.driver.driverName }}
            </el-descriptions-item>
            <el-descriptions-item label="司机状态">
              <el-tag :type="driverStatusTag(auth.driver.driverStatus)" size="small">
                {{ labelOf(DriverStatusLabels, auth.driver.driverStatus) }}
              </el-tag>
            </el-descriptions-item>
            <el-descriptions-item label="审核状态">
              <el-tag :type="auditStatusTag(auth.driver.auditStatus)" size="small">
                {{ labelOf(DriverAuditStatusLabels, auth.driver.auditStatus) }}
              </el-tag>
            </el-descriptions-item>
            <el-descriptions-item label="最近审核意见">
              {{ auth.driver.lastAuditRemark || '-' }}
            </el-descriptions-item>
            <el-descriptions-item label="最近审核时间">
              {{ formatDateTime(auth.driver.lastAuditedAt) }}
            </el-descriptions-item>
            <el-descriptions-item label="创建时间">
              {{ formatDateTime(auth.driver.createdAt) }}
            </el-descriptions-item>
            <el-descriptions-item label="更新时间">
              {{ formatDateTime(auth.driver.updatedAt) }}
            </el-descriptions-item>
          </el-descriptions>
        </div>

        <div class="page-card">
          <h3>审核历史</h3>
          <el-table v-loading="loadingHistory" :data="history" border>
            <el-table-column label="动作" width="110">
              <template #default="{ row }">
                {{ labelOf(AuditActionTypeLabels, row.auditAction) }}
              </template>
            </el-table-column>
            <el-table-column label="状态变化" width="180">
              <template #default="{ row }">
                {{ row.previousAuditStatus === null ? '-' : labelOf(DriverAuditStatusLabels, row.previousAuditStatus) }}
                →
                {{ labelOf(DriverAuditStatusLabels, row.currentAuditStatus) }}
              </template>
            </el-table-column>
            <el-table-column prop="auditRemark" label="审核意见" min-width="200">
              <template #default="{ row }">{{ row.auditRemark || '-' }}</template>
            </el-table-column>
            <el-table-column label="操作人类型" width="140">
              <template #default="{ row }">
                {{ labelOf(AuditOperatorTypeLabels, row.operatorType) }}
              </template>
            </el-table-column>
            <el-table-column label="时间" width="180">
              <template #default="{ row }">{{ formatDateTime(row.createdAt) }}</template>
            </el-table-column>
          </el-table>
        </div>
      </template>
    </template>

    <el-dialog v-model="editDialogVisible" title="修改司机姓名" width="420px">
      <el-form label-width="80px" @submit.prevent>
        <el-form-item label="司机姓名">
          <el-input v-model="editName" maxlength="50" clearable />
        </el-form-item>
      </el-form>
      <el-alert
        type="info"
        :closable="false"
        title="修改资料后审核状态将重置为未提交，需要重新提交审核。"
      />
      <template #footer>
        <el-button @click="editDialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="savingEdit" @click="saveEdit">保存</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { useAuthStore } from '@/stores/auth'
import {
  changeDriverStatusApi,
  createDriverApi,
  getDriverAuditHistoryApi,
  submitDriverAuditApi,
  updateDriverApi
} from '@/api'
import type { DriverAuditRecordDto } from '@/types/models'
import {
  AuditActionTypeLabels,
  AuditOperatorTypeLabels,
  DriverAuditStatus,
  DriverAuditStatusLabels,
  DriverStatus,
  DriverStatusLabels,
  labelOf
} from '@/types/enums'
import { formatDateTime } from '@/utils/format'

const auth = useAuthStore()

const loading = ref(true)
const creating = ref(false)
const createName = ref('')
const editDialogVisible = ref(false)
const editName = ref('')
const savingEdit = ref(false)
const submittingAudit = ref(false)
const changingStatus = ref(false)
const loadingHistory = ref(false)
const history = ref<DriverAuditRecordDto[]>([])

const canSubmitAudit = computed(() => {
  const driver = auth.driver
  if (!driver) {
    return false
  }
  return (
    driver.driverStatus !== DriverStatus.Cancelled &&
    (driver.auditStatus === DriverAuditStatus.NotSubmitted ||
      driver.auditStatus === DriverAuditStatus.Rejected)
  )
})

const canCancel = computed(() => {
  const driver = auth.driver
  return !!driver && driver.driverStatus !== DriverStatus.Cancelled
})

function driverStatusTag(status: number): 'success' | 'warning' | 'info' | 'danger' {
  if (status === DriverStatus.Normal) return 'success'
  if (status === DriverStatus.Disabled) return 'warning'
  return 'info'
}

function auditStatusTag(status: number): 'success' | 'warning' | 'info' | 'danger' {
  if (status === DriverAuditStatus.Approved) return 'success'
  if (status === DriverAuditStatus.Pending) return 'warning'
  if (status === DriverAuditStatus.Rejected) return 'danger'
  return 'info'
}

onMounted(async () => {
  try {
    await auth.loadDriver(true)
  } catch {
    // 已统一提示。
  } finally {
    loading.value = false
  }
  if (auth.driver) {
    await loadHistory()
  }
})

async function loadHistory(): Promise<void> {
  const driver = auth.driver
  if (!driver) {
    return
  }
  loadingHistory.value = true
  try {
    const result = await getDriverAuditHistoryApi(driver.id)
    history.value = result.items
  } catch {
    history.value = []
  } finally {
    loadingHistory.value = false
  }
}

async function createDriver(): Promise<void> {
  const name = createName.value.trim()
  if (!name) {
    ElMessage.warning('请输入司机姓名')
    return
  }
  creating.value = true
  try {
    await createDriverApi({ driverName: name })
    await auth.loadDriver(true)
    createName.value = ''
    ElMessage.success('司机档案已建立')
    await loadHistory()
  } catch {
    // 已统一提示。
  } finally {
    creating.value = false
  }
}

function openEditDialog(): void {
  editName.value = auth.driver?.driverName ?? ''
  editDialogVisible.value = true
}

async function saveEdit(): Promise<void> {
  const driver = auth.driver
  if (!driver) {
    return
  }
  const name = editName.value.trim()
  if (!name) {
    ElMessage.warning('请输入司机姓名')
    return
  }
  savingEdit.value = true
  try {
    await updateDriverApi(driver.id, { driverName: name, rowVersion: driver.rowVersion })
    editDialogVisible.value = false
    await auth.loadDriver(true)
    ElMessage.success('司机资料已更新')
  } catch {
    // 已统一提示。
  } finally {
    savingEdit.value = false
  }
}

async function submitAudit(): Promise<void> {
  const driver = auth.driver
  if (!driver) {
    return
  }
  try {
    await ElMessageBox.confirm('确认提交司机资料审核吗？', '提交审核', { type: 'info' })
  } catch {
    return
  }
  submittingAudit.value = true
  try {
    await submitDriverAuditApi(driver.id, driver.rowVersion)
    await auth.loadDriver(true)
    await loadHistory()
    ElMessage.success('已提交审核')
  } catch {
    // 已统一提示。
  } finally {
    submittingAudit.value = false
  }
}

async function cancelDriver(): Promise<void> {
  const driver = auth.driver
  if (!driver) {
    return
  }
  try {
    await ElMessageBox.confirm(
      '注销后司机档案将不能继续使用，且不可恢复。确认注销吗？',
      '注销司机档案',
      { type: 'warning', confirmButtonText: '确认注销' }
    )
  } catch {
    return
  }
  changingStatus.value = true
  try {
    await changeDriverStatusApi(driver.id, DriverStatus.Cancelled, driver.rowVersion)
    await auth.loadDriver(true)
    await loadHistory()
    ElMessage.success('司机档案已注销')
  } catch {
    // 已统一提示。
  } finally {
    changingStatus.value = false
  }
}
</script>
