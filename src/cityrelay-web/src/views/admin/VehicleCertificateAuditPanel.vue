<template>
  <div>
    <div class="toolbar">
      <el-button :loading="loading" @click="load">刷新</el-button>
    </div>

    <el-table v-loading="loading" :data="items" border>
      <el-table-column prop="certificateNo" label="证件编号" width="150">
        <template #default="{ row }">{{ shortNo(row.certificateNo) }}</template>
      </el-table-column>
      <el-table-column label="证件类型" width="130">
        <template #default="{ row }">
          {{ labelOf(VehicleCertificateTypeLabels, row.certificateType) }}
        </template>
      </el-table-column>
      <el-table-column prop="plateNumber" label="车牌号" width="120" />
      <el-table-column label="车辆编号" width="150">
        <template #default="{ row }">{{ shortNo(row.vehicleNo) }}</template>
      </el-table-column>
      <el-table-column label="车主用户" width="100">
        <template #default="{ row }">{{ row.ownerUserId }}</template>
      </el-table-column>
      <el-table-column label="证件号码" width="100">
        <template #default="{ row }">
          {{ row.hasCertificateNumber ? '已填写' : '未填写' }}
        </template>
      </el-table-column>
      <el-table-column label="签发日期" width="110">
        <template #default="{ row }">{{ row.issueDate ?? '-' }}</template>
      </el-table-column>
      <el-table-column label="到期日期" width="110">
        <template #default="{ row }">{{ row.expiryDate ?? '-' }}</template>
      </el-table-column>
      <el-table-column label="审核状态" width="100">
        <template #default="{ row }">
          <el-tag type="warning" size="small">
            {{ labelOf(VehicleCertificateStatusLabels, row.certificateStatus) }}
          </el-tag>
        </template>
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

    <el-dialog v-model="reviewVisible" :title="reviewTitle" width="480px">
      <el-form label-width="90px" @submit.prevent>
        <el-form-item label="车牌号">
          <span>{{ reviewTarget?.plateNumber ?? '-' }}</span>
        </el-form-item>
        <el-form-item label="证件类型">
          <span>{{ reviewTarget ? labelOf(VehicleCertificateTypeLabels, reviewTarget.certificateType) : '-' }}</span>
        </el-form-item>
        <el-form-item label="到期日期">
          <span>{{ reviewTarget?.expiryDate ?? '-' }}</span>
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
import { ElMessage } from 'element-plus'
import {
  approveVehicleCertificateAuditApi,
  getPendingVehicleCertificateAuditsApi,
  rejectVehicleCertificateAuditApi
} from '@/api'
import type { PendingVehicleCertificateAuditItemDto } from '@/types/models'
import {
  VehicleCertificateStatusLabels,
  VehicleCertificateTypeLabels,
  labelOf
} from '@/types/enums'
import { formatDateTime } from '@/utils/format'

const loading = ref(false)
const items = ref<PendingVehicleCertificateAuditItemDto[]>([])
const pageNumber = ref(1)
const pageSize = ref(20)
const total = ref(0)

const reviewVisible = ref(false)
const reviewMode = ref<'approve' | 'reject'>('approve')
const reviewTarget = ref<PendingVehicleCertificateAuditItemDto | null>(null)
const reviewRemark = ref('')
const submitting = ref(false)

const reviewTitle = computed(() =>
  reviewMode.value === 'approve' ? '审核通过车辆证件' : '审核拒绝车辆证件'
)

onMounted(load)

function shortNo(value: string): string {
  return value.length > 12 ? value.slice(0, 12) : value
}

async function load(): Promise<void> {
  loading.value = true
  try {
    const result = await getPendingVehicleCertificateAuditsApi(
      pageNumber.value,
      pageSize.value
    )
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

function openReview(
  row: PendingVehicleCertificateAuditItemDto,
  mode: 'approve' | 'reject'
): void {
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
      await approveVehicleCertificateAuditApi(target.id, payload)
      ElMessage.success('车辆证件审核已通过')
    } else {
      await rejectVehicleCertificateAuditApi(target.id, payload)
      ElMessage.success('车辆证件审核已拒绝')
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
