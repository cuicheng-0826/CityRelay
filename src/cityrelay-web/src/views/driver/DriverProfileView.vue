<template>
  <div class="page-container">
    <div v-if="loading" class="page-card empty-tip">加载中…</div>

    <template v-else>
      <div v-if="!auth.driver" class="page-card">
        <h3>建立司机档案</h3>
        <el-alert
          type="info"
          :closable="false"
          title="尚未建立司机档案。填写司机姓名后即可建立档案，同一用户同时只能保留一份未注销的司机档案；注销后可重新建立新档案。"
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
              <el-button v-if="canEdit" @click="openEditDialog">修改姓名</el-button>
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
              <el-button
                v-if="isCancelled"
                type="primary"
                @click="reregisterDialogVisible = true"
              >
                重新建立司机档案
              </el-button>
            </el-space>
          </div>

          <el-alert
            v-if="isCancelled"
            type="warning"
            :closable="false"
            style="margin-bottom: 12px"
            title="司机档案已注销，不能继续用于司机业务。如需再次成为司机，可重新建立新的司机档案；新档案需重新提交证件并重新审核。"
          />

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

    <el-dialog v-model="reregisterDialogVisible" title="重新建立司机档案" width="420px">
      <el-form label-width="80px" @submit.prevent>
        <el-form-item label="司机姓名">
          <el-input
            v-model="reregisterName"
            maxlength="50"
            placeholder="请输入司机姓名"
            clearable
          />
        </el-form-item>
      </el-form>
      <el-alert
        type="info"
        :closable="false"
        title="将创建一份新的司机档案（新司机编号），状态为正常、审核状态为未提交；原已注销档案保留为历史。"
      />
      <template #footer>
        <el-button @click="reregisterDialogVisible = false">取消</el-button>
        <el-button
          type="primary"
          :loading="reregistering"
          @click="reregisterDriver"
        >
          确定建立
        </el-button>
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
const reregisterDialogVisible = ref(false)
const reregisterName = ref('')
const reregistering = ref(false)
const submittingAudit = ref(false)
const changingStatus = ref(false)
const loadingHistory = ref(false)
const history = ref<DriverAuditRecordDto[]>([])

const isCancelled = computed(
  () => auth.driver?.driverStatus === DriverStatus.Cancelled
)

const canEdit = computed(
  () => !!auth.driver && auth.driver.driverStatus !== DriverStatus.Cancelled
)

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

async function reregisterDriver(): Promise<void> {
  const name = reregisterName.value.trim()
  if (!name) {
    ElMessage.warning('请输入司机姓名')
    return
  }
  reregistering.value = true
  try {
    await createDriverApi({ driverName: name })
    reregisterDialogVisible.value = false
    reregisterName.value = ''
    await auth.loadDriver(true)
    await loadHistory()
    ElMessage.success('新的司机档案已建立')
  } catch {
    // 已统一提示。
  } finally {
    reregistering.value = false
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
      '注销后司机档案将不能继续使用；如需再次成为司机，可重新建立新的司机档案。确认注销吗？',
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
