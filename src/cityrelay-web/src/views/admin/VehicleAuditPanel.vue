<template>
  <div>
    <el-alert
      v-if="manualAuditEnabled === false"
      type="info"
      :closable="false"
      style="margin-bottom: 12px"
      title="车辆资料无需人工审核：新提交的车辆资料将自动审核通过"
    >
      <el-button
        v-if="total > 0"
        type="warning"
        size="small"
        :loading="autoApproving"
        style="margin-left: 12px"
        @click="autoApproveAll"
      >
        一键自动通过全部待审核（{{ total }}）
      </el-button>
    </el-alert>

    <div class="toolbar">
      <el-button :loading="loading" @click="load">刷新</el-button>
    </div>

    <el-table v-loading="loading" :data="items" border>
      <el-table-column prop="vehicleNo" label="车辆编号" width="150" />
      <el-table-column prop="plateNumber" label="车牌号" width="120" />
      <el-table-column label="车型" width="100">
        <template #default="{ row }">{{ labelOf(VehicleTypeLabels, row.vehicleType) }}</template>
      </el-table-column>
      <el-table-column label="车长(米)" width="100">
        <template #default="{ row }">{{ row.vehicleLength ?? '-' }}</template>
      </el-table-column>
      <el-table-column label="载重(吨)" width="100">
        <template #default="{ row }">{{ row.loadWeight ?? '-' }}</template>
      </el-table-column>
      <el-table-column label="车辆状态" width="100">
        <template #default="{ row }">
          <el-tag :type="statusTag(row.vehicleStatus)" size="small">
            {{ labelOf(VehicleStatusLabels, row.vehicleStatus) }}
          </el-tag>
        </template>
      </el-table-column>
      <el-table-column label="审核状态" width="100">
        <template #default="{ row }">
          <el-tag type="warning" size="small">
            {{ labelOf(VehicleAuditStatusLabels, row.auditStatus) }}
          </el-tag>
        </template>
      </el-table-column>
      <el-table-column label="车主用户" width="100">
        <template #default="{ row }">{{ row.ownerUserId }}</template>
      </el-table-column>
      <el-table-column label="提交时间" width="170">
        <template #default="{ row }">{{ formatDateTime(row.updatedAt) }}</template>
      </el-table-column>
      <el-table-column label="操作" width="160" fixed="right">
        <template #default="{ row }">
          <el-button link type="success" @click="openReview(row, 'approve')">通过</el-button>
          <el-button link type="danger" @click="openReview(row, 'reject')">拒绝</el-button>
        </template>
      </el-table-column>
    </el-table>

    <div class="pagination-bar">
      <el-pagination
        v-model:current-page="pageNumber"
        v-model:page-size="pageSize"
        :total="total"
        :page-sizes="[10, 20, 50]"
        layout="total, sizes, prev, pager, next"
        @current-change="load"
        @size-change="onSizeChange"
      />
    </div>

    <el-dialog v-model="reviewVisible" :title="reviewTitle" width="460px">
      <el-form label-width="90px" @submit.prevent>
        <el-form-item label="车牌号">
          <span>{{ reviewTarget?.plateNumber ?? '-' }}</span>
        </el-form-item>
        <el-form-item label="审核意见" :required="reviewMode === 'reject'">
          <el-input
            v-model="reviewRemark"
            type="textarea"
            :rows="3"
            maxlength="500"
            show-word-limit
            :placeholder="reviewMode === 'reject' ? '拒绝时必须填写审核意见' : '可选填写审核意见'"
          />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="reviewVisible = false">取消</el-button>
        <el-button
          :type="reviewMode === 'approve' ? 'primary' : 'danger'"
          :loading="submitting"
          @click="confirmReview"
        >
          确认{{ reviewMode === 'approve' ? '通过' : '拒绝' }}
        </el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import {
  approveVehicleAuditApi,
  autoApprovePendingVehiclesApi,
  getPendingVehicleAuditsApi,
  getVehicleAuditToggleApi,
  rejectVehicleAuditApi
} from '@/api'
import type { VehicleDto } from '@/types/models'
import {
  VehicleAuditStatusLabels,
  VehicleStatus,
  VehicleStatusLabels,
  VehicleTypeLabels,
  labelOf
} from '@/types/enums'
import { formatDateTime } from '@/utils/format'

const loading = ref(false)
const items = ref<VehicleDto[]>([])
const pageNumber = ref(1)
const pageSize = ref(20)
const total = ref(0)
const manualAuditEnabled = ref<boolean | null>(null)
const autoApproving = ref(false)

const reviewVisible = ref(false)
const reviewMode = ref<'approve' | 'reject'>('approve')
const reviewTarget = ref<VehicleDto | null>(null)
const reviewRemark = ref('')
const submitting = ref(false)

const reviewTitle = computed(() =>
  reviewMode.value === 'approve' ? '审核通过车辆' : '审核拒绝车辆'
)

function statusTag(status: number): 'success' | 'warning' | 'info' {
  if (status === VehicleStatus.Normal) return 'success'
  if (status === VehicleStatus.Disabled) return 'warning'
  return 'info'
}

onMounted(() => {
  void load()
  void loadToggle()
})

async function loadToggle(): Promise<void> {
  try {
    const state = await getVehicleAuditToggleApi()
    manualAuditEnabled.value = state.manualAuditEnabled
  } catch {
    manualAuditEnabled.value = null
  }
}

async function autoApproveAll(): Promise<void> {
  try {
    await ElMessageBox.confirm(
      '确认将当前全部待审核车辆自动通过吗？该操作不可撤销。',
      '一键自动通过',
      { type: 'warning' }
    )
  } catch {
    return
  }
  autoApproving.value = true
  try {
    const result = await autoApprovePendingVehiclesApi()
    if (result.approvedCount === 0) {
      ElMessage.info('当前没有待审核的车辆')
    } else {
      ElMessage.success(`已自动通过 ${result.approvedCount} 条待审核车辆`)
    }
    await load()
  } catch {
    // 已统一提示。
  } finally {
    autoApproving.value = false
  }
}

async function load(): Promise<void> {
  loading.value = true
  try {
    const result = await getPendingVehicleAuditsApi(pageNumber.value, pageSize.value)
    items.value = result.items
    total.value = result.totalCount
    if (items.value.length === 0 && pageNumber.value > 1) {
      pageNumber.value -= 1
      await load()
    }
  } catch {
    items.value = []
  } finally {
    loading.value = false
  }
}

function onSizeChange(): void {
  pageNumber.value = 1
  void load()
}

function openReview(row: VehicleDto, mode: 'approve' | 'reject'): void {
  reviewTarget.value = row
  reviewMode.value = mode
  reviewRemark.value = ''
  reviewVisible.value = true
}

async function confirmReview(): Promise<void> {
  const target = reviewTarget.value
  if (!target) {
    return
  }
  const remark = reviewRemark.value.trim()
  if (reviewMode.value === 'reject' && !remark) {
    ElMessage.warning('审核拒绝时必须填写审核意见')
    return
  }
  submitting.value = true
  try {
    const payload = { rowVersion: target.rowVersion, auditRemark: remark || null }
    if (reviewMode.value === 'approve') {
      await approveVehicleAuditApi(target.id, payload)
      ElMessage.success('车辆审核已通过')
    } else {
      await rejectVehicleAuditApi(target.id, payload)
      ElMessage.success('车辆审核已拒绝')
    }
    reviewVisible.value = false
    await load()
  } catch {
    // 已统一提示。
  } finally {
    submitting.value = false
  }
}
</script>
