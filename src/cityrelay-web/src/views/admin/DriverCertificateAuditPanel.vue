<template>
  <div>
    <div class="page-header">
      <h3>司机证件审核</h3>
      <el-button :loading="loading" @click="load">刷新</el-button>
    </div>

    <el-alert
      v-if="manualAuditEnabled === false"
      type="info"
      :closable="false"
      style="margin-bottom: 12px"
      title="司机证件无需人工审核：新提交的司机证件将自动审核通过"
    >
      <el-button
        v-if="pendingCount > 0"
        type="warning"
        size="small"
        :loading="autoApproving"
        style="margin-left: 12px"
        @click="autoApproveAll"
      >
        一键自动通过全部待审核（{{ pendingCount }}）
      </el-button>
    </el-alert>

    <el-alert
      type="info"
      :closable="false"
      title="证件号码为密文存储，手机号仅支持完整号码精确查询；列表包含历史版本，仅当前版本且待审核的证件可执行审核。"
      style="margin-bottom: 12px"
    />

    <el-form :inline="true" @submit.prevent>
      <el-form-item label="司机姓名">
        <el-input
          v-model="filters.driverName"
          placeholder="支持模糊匹配"
          clearable
          style="width: 160px"
          @keyup.enter="search"
        />
      </el-form-item>
      <el-form-item label="手机号">
        <el-input
          v-model="filters.phone"
          placeholder="完整号码精确匹配"
          clearable
          style="width: 170px"
          @keyup.enter="search"
        />
      </el-form-item>
      <el-form-item label="审核状态">
        <el-select
          v-model="filters.certificateStatus"
          placeholder="全部"
          clearable
          style="width: 130px"
        >
          <el-option
            v-for="(label, value) in DriverCertificateStatusLabels"
            :key="value"
            :label="label"
            :value="Number(value)"
          />
        </el-select>
      </el-form-item>
      <el-form-item label="时间范围">
        <el-date-picker
          v-model="timeRange"
          type="datetimerange"
          range-separator="至"
          start-placeholder="开始时间"
          end-placeholder="结束时间"
          value-format="YYYY-MM-DDTHH:mm:ss"
          style="width: 360px"
        />
      </el-form-item>
      <el-form-item>
        <el-button type="primary" :loading="loading" @click="search">查询</el-button>
        <el-button @click="resetFilters">重置</el-button>
      </el-form-item>
    </el-form>

    <el-table v-loading="loading" :data="items" border @sort-change="onSortChange">
      <el-table-column prop="id" label="ID" width="70" sortable="custom" />
      <el-table-column label="证件编号" width="140">
        <template #default="{ row }">{{ shortNo(row.certificateNo) }}</template>
      </el-table-column>
      <el-table-column label="司机" min-width="150" show-overflow-tooltip>
        <template #default="{ row }">
          {{ row.driverName }}（ID {{ row.driverId }}）
          <div class="muted sub-text">{{ row.driverNo }}</div>
        </template>
      </el-table-column>
      <el-table-column label="所属用户" min-width="160" show-overflow-tooltip>
        <template #default="{ row }">
          {{ row.userNickname }}
          <div class="muted sub-text">
            {{ row.maskedPhone ?? '未登记手机号' }}（ID {{ row.driverUserId }}）
          </div>
        </template>
      </el-table-column>
      <el-table-column label="证件类型" width="110">
        <template #default="{ row }">
          {{ labelOf(DriverCertificateTypeLabels, row.certificateType) }}
        </template>
      </el-table-column>
      <el-table-column prop="certificateStatus" label="审核状态" width="100" sortable="custom">
        <template #default="{ row }">
          <el-tag :type="statusTag(row.certificateStatus)" size="small">
            {{ labelOf(DriverCertificateStatusLabels, row.certificateStatus) }}
          </el-tag>
        </template>
      </el-table-column>
      <el-table-column label="版本" width="80">
        <template #default="{ row }">
          <el-tag v-if="row.isCurrent" type="success" size="small">当前</el-tag>
          <span v-else class="muted">历史</span>
        </template>
      </el-table-column>
      <el-table-column label="有效期" width="200">
        <template #default="{ row }">
          {{ row.issueDate ?? '-' }} ~ {{ row.expiryDate ?? '-' }}
        </template>
      </el-table-column>
      <el-table-column label="证件材料" width="130">
        <template #default="{ row }">
          {{ materialSummary(row) }}
        </template>
      </el-table-column>
      <el-table-column prop="updatedAt" label="更新时间" width="160" sortable="custom">
        <template #default="{ row }">{{ formatDateTime(row.updatedAt) }}</template>
      </el-table-column>
      <el-table-column label="操作" width="190" fixed="right">
        <template #default="{ row }">
          <el-button link type="primary" @click="openDetail(row)">详情</el-button>
          <el-button v-if="canReview(row)" link type="success" @click="openReview(row, true)">
            通过
          </el-button>
          <el-button v-if="canReview(row)" link type="danger" @click="openReview(row, false)">
            拒绝
          </el-button>
        </template>
      </el-table-column>
    </el-table>

    <div class="pagination-bar">
      <el-pagination
        v-model:current-page="pageNumber"
        v-model:page-size="pageSize"
        :total="total"
        :page-sizes="[10, 20, 50, 100]"
        layout="total, sizes, prev, pager, next"
        @current-change="load"
        @size-change="onSizeChange"
      />
    </div>

    <el-dialog v-model="detailVisible" title="证件详情" width="640px">
      <el-descriptions v-if="detailRow" :column="2" border>
        <el-descriptions-item label="证件编号">{{ detailRow.certificateNo }}</el-descriptions-item>
        <el-descriptions-item label="证件类型">
          {{ labelOf(DriverCertificateTypeLabels, detailRow.certificateType) }}
        </el-descriptions-item>
        <el-descriptions-item label="司机">
          {{ detailRow.driverName }}（ID {{ detailRow.driverId }}）
        </el-descriptions-item>
        <el-descriptions-item label="司机编号">{{ detailRow.driverNo }}</el-descriptions-item>
        <el-descriptions-item label="所属用户">
          {{ detailRow.userNickname }}（ID {{ detailRow.driverUserId }}）
        </el-descriptions-item>
        <el-descriptions-item label="手机号">
          {{ detailRow.maskedPhone ?? '未登记' }}
        </el-descriptions-item>
        <el-descriptions-item label="证件号码">
          {{ detailRow.hasCertificateNumber ? '已设置' : '未设置' }}
        </el-descriptions-item>
        <el-descriptions-item label="证件材料">{{ materialSummary(detailRow) }}</el-descriptions-item>
        <el-descriptions-item label="签发日期">{{ detailRow.issueDate ?? '-' }}</el-descriptions-item>
        <el-descriptions-item label="到期日期">{{ detailRow.expiryDate ?? '-' }}</el-descriptions-item>
        <el-descriptions-item label="版本">
          {{ detailRow.isCurrent ? '当前版本' : '历史版本' }}
        </el-descriptions-item>
        <el-descriptions-item label="审核状态">
          <el-tag :type="statusTag(detailRow.certificateStatus)" size="small">
            {{ labelOf(DriverCertificateStatusLabels, detailRow.certificateStatus) }}
          </el-tag>
        </el-descriptions-item>
        <el-descriptions-item label="创建时间">
          {{ formatDateTime(detailRow.createdAt) }}
        </el-descriptions-item>
        <el-descriptions-item label="更新时间">
          {{ formatDateTime(detailRow.updatedAt) }}
        </el-descriptions-item>
      </el-descriptions>

      <template v-if="detailRow">
        <h4 style="margin: 16px 0 8px">审核记录</h4>
        <el-alert
          type="info"
          :closable="false"
          title="证件审核不产生独立流水，证件行保留最近一条审核记录；历史版本可在列表中查看其各自的审核信息。"
        />
        <el-descriptions :column="2" border style="margin-top: 8px">
          <el-descriptions-item label="审核意见">
            {{ detailRow.auditRemark || '-' }}
          </el-descriptions-item>
          <el-descriptions-item label="审核人">
            {{ detailRow.auditedByUserId === null ? '系统自动' : `用户 ${detailRow.auditedByUserId}` }}
          </el-descriptions-item>
          <el-descriptions-item label="审核时间">
            {{ detailRow.auditedAt ? formatDateTime(detailRow.auditedAt) : '-' }}
          </el-descriptions-item>
          <el-descriptions-item label="更新时间">
            {{ formatDateTime(detailRow.updatedAt) }}
          </el-descriptions-item>
        </el-descriptions>
      </template>

      <template #footer>
        <el-button @click="detailVisible = false">关闭</el-button>
      </template>
    </el-dialog>

    <el-dialog v-model="reviewVisible" :title="reviewTitle" width="520px">
      <el-descriptions v-if="reviewRow" :column="1" border style="margin-bottom: 12px">
        <el-descriptions-item label="司机">
          {{ reviewRow.driverName }}（{{ reviewRow.maskedPhone ?? '未登记手机号' }}）
        </el-descriptions-item>
        <el-descriptions-item label="证件类型">
          {{ labelOf(DriverCertificateTypeLabels, reviewRow.certificateType) }}
        </el-descriptions-item>
        <el-descriptions-item label="有效期">
          {{ reviewRow.issueDate ?? '-' }} ~ {{ reviewRow.expiryDate ?? '-' }}
        </el-descriptions-item>
      </el-descriptions>
      <el-form label-width="80px" @submit.prevent>
        <el-form-item label="审核意见">
          <el-input
            v-model="reviewRemark"
            type="textarea"
            :rows="3"
            :maxlength="500"
            show-word-limit
            :placeholder="reviewApproving ? '通过时选填' : '拒绝时必填'"
          />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="reviewVisible = false">取消</el-button>
        <el-button
          :type="reviewApproving ? 'success' : 'danger'"
          :loading="reviewing"
          @click="submitReview"
        >
          确认{{ reviewApproving ? '通过' : '拒绝' }}
        </el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import {
  approveDriverCertificateAuditApi,
  autoApprovePendingDriverCertificatesApi,
  getAdminDriverCertificatesApi,
  getDriverCertificateAuditToggleApi,
  rejectDriverCertificateAuditApi
} from '@/api'
import type { AdminDriverCertificateListItemDto } from '@/types/models'
import {
  DriverCertificateStatus,
  DriverCertificateStatusLabels,
  DriverCertificateTypeLabels,
  labelOf
} from '@/types/enums'
import { formatDateTime } from '@/utils/format'

const loading = ref(false)
const items = ref<AdminDriverCertificateListItemDto[]>([])
const pageNumber = ref(1)
const pageSize = ref(20)
const total = ref(0)
const sortBy = ref('')
const sortOrder = ref<'asc' | 'desc' | ''>('')
const manualAuditEnabled = ref<boolean | null>(null)
const pendingCount = ref(0)
const autoApproving = ref(false)

const filters = reactive({
  driverName: '',
  phone: '',
  certificateStatus: null as number | null
})
const timeRange = ref<[string, string] | null>(null)

const detailVisible = ref(false)
const detailRow = ref<AdminDriverCertificateListItemDto | null>(null)

const reviewVisible = ref(false)
const reviewRow = ref<AdminDriverCertificateListItemDto | null>(null)
const reviewApproving = ref(true)
const reviewRemark = ref('')
const reviewing = ref(false)

const reviewTitle = computed(() =>
  reviewApproving.value ? '审核通过司机证件' : '审核拒绝司机证件'
)

onMounted(() => {
  void load()
  void loadToggle()
})

async function loadToggle(): Promise<void> {
  try {
    const state = await getDriverCertificateAuditToggleApi()
    manualAuditEnabled.value = state.manualAuditEnabled
    pendingCount.value = state.pendingCount
  } catch {
    manualAuditEnabled.value = null
    pendingCount.value = 0
  }
}

async function autoApproveAll(): Promise<void> {
  try {
    await ElMessageBox.confirm(
      '确认将当前全部待审核司机证件自动通过吗？该操作不可撤销。',
      '一键自动通过',
      { type: 'warning' }
    )
  } catch {
    return
  }
  autoApproving.value = true
  try {
    const result = await autoApprovePendingDriverCertificatesApi()
    if (result.approvedCount === 0) {
      ElMessage.info('当前没有待审核的司机证件')
    } else {
      ElMessage.success(`已自动通过 ${result.approvedCount} 条待审核司机证件`)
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
    const result = await getAdminDriverCertificatesApi({
      pageNumber: pageNumber.value,
      pageSize: pageSize.value,
      driverName: filters.driverName,
      phone: filters.phone,
      certificateStatus: filters.certificateStatus,
      updatedFrom: timeRange.value?.[0] ?? null,
      updatedTo: timeRange.value?.[1] ?? null,
      sortBy: sortBy.value || undefined,
      sortOrder: sortOrder.value || undefined
    })
    items.value = result.items
    total.value = result.totalCount

    // 删除后页码超出总页数时回退到最后一页。
    const maxPage = Math.max(1, Math.ceil(result.totalCount / pageSize.value))
    if (result.items.length === 0 && pageNumber.value > maxPage) {
      pageNumber.value = maxPage
      await load()
    }
  } catch {
    items.value = []
  } finally {
    loading.value = false
  }
  await loadToggle()
}

function search(): void {
  pageNumber.value = 1
  void load()
}

function resetFilters(): void {
  filters.driverName = ''
  filters.phone = ''
  filters.certificateStatus = null
  timeRange.value = null
  pageNumber.value = 1
  void load()
}

function onSizeChange(): void {
  pageNumber.value = 1
  void load()
}

function onSortChange({ prop, order }: { prop: string; order: string | null }): void {
  sortBy.value = order ? prop : ''
  sortOrder.value = order === 'ascending' ? 'asc' : order === 'descending' ? 'desc' : ''
  pageNumber.value = 1
  void load()
}

function statusTag(status: number): 'success' | 'warning' | 'info' | 'danger' {
  if (status === DriverCertificateStatus.Approved) return 'success'
  if (status === DriverCertificateStatus.Pending) return 'warning'
  if (status === DriverCertificateStatus.Rejected) return 'danger'
  return 'info'
}

function canReview(row: AdminDriverCertificateListItemDto): boolean {
  return (
    row.isCurrent &&
    row.certificateStatus === DriverCertificateStatus.Pending &&
    row.rowVersion.length > 0
  )
}

function materialSummary(row: AdminDriverCertificateListItemDto): string {
  const parts: string[] = []
  parts.push(row.frontFileId ? '正面照' : '正面缺')
  parts.push(row.backFileId ? '背面照' : '背面缺')
  return `${parts.join('/')}，证件号码${row.hasCertificateNumber ? '已设置' : '未设置'}`
}

function shortNo(value: string): string {
  return value.length > 12 ? `${value.slice(0, 12)}…` : value
}

function openDetail(row: AdminDriverCertificateListItemDto): void {
  detailRow.value = row
  detailVisible.value = true
}

function openReview(row: AdminDriverCertificateListItemDto, approving: boolean): void {
  reviewRow.value = row
  reviewApproving.value = approving
  reviewRemark.value = ''
  reviewVisible.value = true
}

async function submitReview(): Promise<void> {
  const row = reviewRow.value
  if (!row) {
    return
  }

  const remark = reviewRemark.value.trim()
  if (!reviewApproving.value && !remark) {
    ElMessage.warning('审核拒绝时必须填写审核意见')
    return
  }

  reviewing.value = true
  try {
    const payload = { rowVersion: row.rowVersion, auditRemark: remark || null }
    if (reviewApproving.value) {
      await approveDriverCertificateAuditApi(row.id, payload)
      ElMessage.success('司机证件审核已通过')
    } else {
      await rejectDriverCertificateAuditApi(row.id, payload)
      ElMessage.success('司机证件审核已拒绝')
    }
    reviewVisible.value = false
    await load()
  } catch {
    // 已统一提示。
  } finally {
    reviewing.value = false
  }
}
</script>
