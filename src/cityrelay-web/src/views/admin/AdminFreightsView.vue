<template>
  <div class="page-container admin-page">
    <div class="page-card">
      <el-alert
        v-if="auth.permissionsLoaded && !allowed"
        type="warning"
        :closable="false"
        title="当前账号没有后台货源列表查看权限（需要 FREIGHT_AUDIT）。"
      />
      <div v-else-if="!auth.permissionsLoaded" class="empty-tip">正在加载权限…</div>
      <template v-else>
        <div class="page-header">
          <h3>全部货源</h3>
          <el-button :loading="loading" @click="load">刷新</el-button>
        </div>

        <el-form :inline="true" @submit.prevent>
          <el-form-item label="关键字">
            <el-input
              v-model="filters.keyword"
              placeholder="货源编号 / 标题 / 货物名称 / 货主昵称"
              clearable
              style="width: 280px"
              @keyup.enter="search"
            />
          </el-form-item>
          <el-form-item label="货源状态">
            <el-select v-model="filters.freightStatus" placeholder="全部" clearable style="width: 130px">
              <el-option
                v-for="(label, value) in FreightStatusLabels"
                :key="value"
                :label="label"
                :value="Number(value)"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="审核状态">
            <el-select v-model="filters.auditStatus" placeholder="全部" clearable style="width: 130px">
              <el-option
                v-for="(label, value) in FreightAuditStatusLabels"
                :key="value"
                :label="label"
                :value="Number(value)"
              />
            </el-select>
          </el-form-item>
          <el-form-item>
            <el-button type="primary" :loading="loading" @click="search">查询</el-button>
            <el-button @click="resetFilters">重置</el-button>
          </el-form-item>
        </el-form>

        <div class="muted list-tip">
          取消管理员审核后，货源默认由发布人自行上架；平台管理员（PLATFORM_ADMIN + FREIGHT_AUDIT）可在操作列执行上架、恢复上架或下架并记录审计，平台审核员仅可查看。
        </div>

        <el-table v-loading="loading" :data="items" border @sort-change="onSortChange">
          <el-table-column prop="id" label="ID" width="80" sortable="custom" />
          <el-table-column prop="freightNo" label="货源编号" min-width="170" show-overflow-tooltip sortable="custom" />
          <el-table-column label="货源" min-width="220" show-overflow-tooltip>
            <template #default="{ row }">
              <div>{{ row.freightTitle }}</div>
              <div class="muted sub-text">
                {{ row.cargoName }}{{ row.cargoType ? ` · ${row.cargoType}` : '' }}
              </div>
            </template>
          </el-table-column>
          <el-table-column label="货主" min-width="140" show-overflow-tooltip>
            <template #default="{ row }">
              {{ row.publisherNickname }}
              <div class="muted sub-text">用户 ID {{ row.publisherUserId }}</div>
            </template>
          </el-table-column>
          <el-table-column label="起点" min-width="150" show-overflow-tooltip>
            <template #default="{ row }">
              {{ formatRegion(row.originProvinceCode, row.originCityCode) }}
            </template>
          </el-table-column>
          <el-table-column label="终点" min-width="150" show-overflow-tooltip>
            <template #default="{ row }">
              {{ formatRegion(row.destinationProvinceCode, row.destinationCityCode) }}
            </template>
          </el-table-column>
          <el-table-column label="期望价" width="130" align="right">
            <template #default="{ row }">{{ priceText(row) }}</template>
          </el-table-column>
          <el-table-column label="可见范围" width="150" show-overflow-tooltip>
            <template #default="{ row }">
              {{ labelOf(FreightVisibilityTypeLabels, row.visibilityType) }}
            </template>
          </el-table-column>
          <el-table-column prop="freightStatus" label="货源状态" width="100" sortable="custom">
            <template #default="{ row }">
              <el-tag :type="statusTag(row.freightStatus)" size="small">
                {{ labelOf(FreightStatusLabels, row.freightStatus) }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column prop="auditStatus" label="审核状态" width="100" sortable="custom">
            <template #default="{ row }">
              <el-tooltip v-if="row.lastAuditRemark" :content="row.lastAuditRemark" placement="top">
                <el-tag :type="auditTag(row.auditStatus)" size="small">
                  {{ labelOf(FreightAuditStatusLabels, row.auditStatus) }}
                </el-tag>
              </el-tooltip>
              <el-tag v-else :type="auditTag(row.auditStatus)" size="small">
                {{ labelOf(FreightAuditStatusLabels, row.auditStatus) }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column prop="freightVersion" label="版本" width="80" sortable="custom" />
          <el-table-column prop="publishedAt" label="发布时间" width="160" sortable="custom">
            <template #default="{ row }">{{ formatDateTime(row.publishedAt) }}</template>
          </el-table-column>
          <el-table-column prop="updatedAt" label="更新时间" width="160" sortable="custom">
            <template #default="{ row }">{{ formatDateTime(row.updatedAt) }}</template>
          </el-table-column>
          <el-table-column label="操作" width="190" fixed="right">
            <template #default="{ row }">
              <el-button link type="primary" size="small" @click="openDetail(row)">查看</el-button>
              <template v-if="isTerminalStatus(row.freightStatus)">
                <span class="muted" title="已过期或已成交货源不可上下架">不可操作</span>
              </template>
              <template v-else>
                <el-button
                  v-if="canPublishRow(row)"
                  link
                  type="success"
                  size="small"
                  :loading="changingId === row.id"
                  :disabled="!canOperate || isExpired(row)"
                  :title="publishTitle(row)"
                  @click="changeStatus(row, FreightStatus.Recruiting)"
                >
                  上架
                </el-button>
                <el-button
                  v-if="row.freightStatus === FreightStatus.Paused"
                  link
                  type="primary"
                  size="small"
                  :loading="changingId === row.id"
                  :disabled="!canOperate"
                  :title="operateDeniedTitle"
                  @click="changeStatus(row, FreightStatus.Recruiting)"
                >
                  恢复上架
                </el-button>
                <el-button
                  v-if="canOfflineRow(row)"
                  link
                  type="danger"
                  size="small"
                  :loading="changingId === row.id"
                  :disabled="!canOperate"
                  :title="operateDeniedTitle"
                  @click="changeStatus(row, FreightStatus.Offline)"
                >
                  下架
                </el-button>
              </template>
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
      </template>
    </div>

    <el-dialog v-model="detailVisible" title="货源详情" width="860px" @closed="detailRow = null">
      <template v-if="detailRow">
        <el-descriptions :column="2" border>
          <el-descriptions-item label="货源 ID">{{ detailRow.id }}</el-descriptions-item>
          <el-descriptions-item label="货源编号">{{ detailRow.freightNo }}</el-descriptions-item>
          <el-descriptions-item label="货源标题" :span="2">{{ detailRow.freightTitle }}</el-descriptions-item>
          <el-descriptions-item label="货主">
            {{ detailRow.publisherNickname }}（用户 ID {{ detailRow.publisherUserId }}）
          </el-descriptions-item>
          <el-descriptions-item label="货物名称">{{ detailRow.cargoName }}</el-descriptions-item>
          <el-descriptions-item label="货物类型">{{ detailRow.cargoType || '-' }}</el-descriptions-item>
          <el-descriptions-item label="货源版本">V{{ detailRow.freightVersion }}</el-descriptions-item>
          <el-descriptions-item label="重量">{{ quantityText(detailRow.weight, detailRow.weightUnit, WeightUnitOptions) }}</el-descriptions-item>
          <el-descriptions-item label="体积">{{ quantityText(detailRow.volume, detailRow.volumeUnit, VolumeUnitOptions) }}</el-descriptions-item>
          <el-descriptions-item label="数量">{{ quantityText(detailRow.quantity, detailRow.quantityUnit, QuantityUnitOptions) }}</el-descriptions-item>
          <el-descriptions-item label="可见范围">
            {{ labelOf(FreightVisibilityTypeLabels, detailRow.visibilityType) }}
          </el-descriptions-item>
          <el-descriptions-item label="起点">
            {{ regionText(detailRow.originProvinceCode, detailRow.originCityCode, detailRow.originDistrictCode) }}
          </el-descriptions-item>
          <el-descriptions-item label="终点">
            {{ regionText(detailRow.destinationProvinceCode, detailRow.destinationCityCode, detailRow.destinationDistrictCode) }}
          </el-descriptions-item>
          <el-descriptions-item label="装货时间" :span="2">{{ loadingTimeText(detailRow) }}</el-descriptions-item>
          <el-descriptions-item label="计价方式">
            {{ labelOf(FreightPricingTypeLabels, detailRow.pricingType) }}
          </el-descriptions-item>
          <el-descriptions-item label="期望价">{{ priceText(detailRow) }}</el-descriptions-item>
          <el-descriptions-item label="货源状态">
            <el-tag :type="statusTag(detailRow.freightStatus)" size="small">
              {{ labelOf(FreightStatusLabels, detailRow.freightStatus) }}
            </el-tag>
          </el-descriptions-item>
          <el-descriptions-item label="审核状态">
            <el-tag :type="auditTag(detailRow.auditStatus)" size="small">
              {{ labelOf(FreightAuditStatusLabels, detailRow.auditStatus) }}
            </el-tag>
          </el-descriptions-item>
          <el-descriptions-item label="最近审核意见" :span="2">
            {{ detailRow.lastAuditRemark || '-' }}
          </el-descriptions-item>
          <el-descriptions-item label="最近审核时间">{{ formatDateTime(detailRow.lastAuditedAt) }}</el-descriptions-item>
          <el-descriptions-item label="发布时间">{{ formatDateTime(detailRow.publishedAt) }}</el-descriptions-item>
          <el-descriptions-item label="过期时间">{{ formatDateTime(detailRow.expiresAt) }}</el-descriptions-item>
          <el-descriptions-item label="创建时间">{{ formatDateTime(detailRow.createdAt) }}</el-descriptions-item>
          <el-descriptions-item label="更新时间" :span="2">{{ formatDateTime(detailRow.updatedAt) }}</el-descriptions-item>
        </el-descriptions>
      </template>
      <template #footer>
        <el-button @click="detailVisible = false">关闭</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { changeAdminFreightStatusApi, getAdminFreightsApi } from '@/api'
import { CityOptionsByProvince, ProvinceOptions } from '@/data/regions'
import { useAuthStore } from '@/stores/auth'
import {
  FreightAuditStatus,
  FreightAuditStatusLabels,
  FreightLoadingTimeType,
  FreightLoadingTimeTypeLabels,
  FreightPricingType,
  FreightPricingTypeLabels,
  FreightStatus,
  FreightStatusLabels,
  FreightVisibilityTypeLabels,
  PermissionCodes,
  QuantityUnitOptions,
  RoleCodes,
  VolumeUnitOptions,
  WeightUnitOptions,
  labelOf
} from '@/types/enums'
import type { AdminFreightListItemDto } from '@/types/models'
import { formatDateTime, formatMoney } from '@/utils/format'

const auth = useAuthStore()
const allowed = computed(() => auth.hasPermission(PermissionCodes.FreightAudit))
const canOperate = computed(
  () => allowed.value && auth.hasRole(RoleCodes.PlatformAdmin)
)
const operateDeniedTitle = computed(() =>
  canOperate.value ? '' : '需要平台管理员角色（PLATFORM_ADMIN）与 FREIGHT_AUDIT 权限'
)

const loading = ref(false)
const items = ref<AdminFreightListItemDto[]>([])
const pageNumber = ref(1)
const pageSize = ref(20)
const total = ref(0)
const sortBy = ref('id')
const sortOrder = ref<'asc' | 'desc'>('desc')
const changingId = ref<number | null>(null)
const detailVisible = ref(false)
const detailRow = ref<AdminFreightListItemDto | null>(null)

const filters = reactive({
  keyword: '',
  freightStatus: null as number | null,
  auditStatus: null as number | null
})

const provinceNameByCode = new Map(ProvinceOptions.map((item) => [item.code, item.name]))

function formatRegion(provinceCode: string, cityCode: string): string {
  const province = provinceNameByCode.get(provinceCode) ?? provinceCode
  const city = CityOptionsByProvince[provinceCode]?.find((item) => item.code === cityCode)?.name
  if (!city || city === province || city === '市辖区') {
    return province
  }
  return `${province} ${city}`
}

function regionText(provinceCode: string, cityCode: string, districtCode: string | null): string {
  const base = formatRegion(provinceCode, cityCode)
  return districtCode ? `${base} ${districtCode}` : base
}

function quantityText(
  value: number | null,
  unit: number | null,
  options: Array<{ value: number; label: string }>
): string {
  if (value === null) return '-'
  const unitLabel = unit === null ? '' : options.find((x) => x.value === unit)?.label ?? String(unit)
  return unitLabel ? `${value} ${unitLabel}` : String(value)
}

function loadingTimeText(row: AdminFreightListItemDto): string {
  const label = labelOf(FreightLoadingTimeTypeLabels, row.loadingTimeType)
  if (row.loadingTimeType === FreightLoadingTimeType.SpecifiedRange) {
    return `${label}（${formatDateTime(row.loadingStartAt)} ~ ${formatDateTime(row.loadingEndAt)}）`
  }
  return label
}

function priceText(row: AdminFreightListItemDto): string {
  if (row.pricingType === FreightPricingType.DriverQuotation && row.expectedPrice === null) {
    return '司机报价'
  }
  return formatMoney(row.expectedPrice, row.currencyCode)
}

function statusTag(status: number): 'success' | 'warning' | 'info' | 'danger' {
  if (status === FreightStatus.Recruiting) return 'success'
  if (status === FreightStatus.Paused) return 'warning'
  if (status === FreightStatus.Expired) return 'danger'
  return 'info'
}

function auditTag(status: number): 'success' | 'warning' | 'danger' | 'info' {
  if (status === FreightAuditStatus.Approved) return 'success'
  if (status === FreightAuditStatus.Pending) return 'warning'
  if (status === FreightAuditStatus.Rejected) return 'danger'
  return 'info'
}

function isTerminalStatus(status: number): boolean {
  return status === FreightStatus.Expired || status === FreightStatus.Dealed
}

function isExpired(row: AdminFreightListItemDto): boolean {
  return !!row.expiresAt && new Date(row.expiresAt).getTime() <= Date.now()
}

function canPublishRow(row: AdminFreightListItemDto): boolean {
  return (
    row.freightStatus === FreightStatus.Draft ||
    row.freightStatus === FreightStatus.PendingAudit ||
    row.freightStatus === FreightStatus.Offline
  )
}

function canOfflineRow(row: AdminFreightListItemDto): boolean {
  return row.freightStatus === FreightStatus.Recruiting || row.freightStatus === FreightStatus.Paused
}

function publishTitle(row: AdminFreightListItemDto): string {
  if (!canOperate.value) return operateDeniedTitle.value
  if (isExpired(row)) return '货源已过期，不能上架'
  return ''
}

function openDetail(row: AdminFreightListItemDto): void {
  detailRow.value = row
  detailVisible.value = true
}

function actionLabel(row: AdminFreightListItemDto, targetStatus: number): string {
  if (targetStatus === FreightStatus.Offline) return '下架'
  return row.freightStatus === FreightStatus.Paused ? '恢复上架' : '上架'
}

async function changeStatus(row: AdminFreightListItemDto, targetStatus: number): Promise<void> {
  if (!canOperate.value) {
    return
  }
  const actionText = actionLabel(row, targetStatus)
  const tip =
    targetStatus === FreightStatus.Offline
      ? '下架后司机端将不再可见该货源。'
      : row.freightStatus === FreightStatus.Paused
        ? '恢复后货源重新进入招募中，发布时间保持不变。'
        : '上架后货源进入招募中，审核状态置为通过并记录上架历史。'
  try {
    await ElMessageBox.confirm(
      `确认${actionText}货源「${row.freightTitle}」（${row.freightNo}）吗？${tip}`,
      `货源状态变更：${actionText}`,
      {
        type: 'warning',
        confirmButtonText: `确认${actionText}`,
        cancelButtonText: '取消',
        confirmButtonClass: targetStatus === FreightStatus.Offline ? 'el-button--danger' : ''
      }
    )
  } catch {
    return
  }

  changingId.value = row.id
  try {
    await changeAdminFreightStatusApi(row.id, targetStatus, row.rowVersion)
    ElMessage.success(`已${actionText}货源「${row.freightTitle}」`)
    await load()
  } catch {
    // 错误提示由接口拦截器统一给出，刷新列表以同步最新状态与 RowVersion。
    await load()
  } finally {
    changingId.value = null
  }
}

onMounted(async () => {
  await auth.loadPermissions()
  if (allowed.value) {
    await load()
  }
})

async function load(): Promise<void> {
  loading.value = true
  try {
    const result = await getAdminFreightsApi({
      pageNumber: pageNumber.value,
      pageSize: pageSize.value,
      keyword: filters.keyword.trim(),
      freightStatus: filters.freightStatus,
      auditStatus: filters.auditStatus,
      sortBy: sortBy.value,
      sortOrder: sortOrder.value
    })
    items.value = result.items
    total.value = result.totalCount
    if (items.value.length === 0 && pageNumber.value > 1) {
      pageNumber.value -= 1
      await load()
    }
  } catch {
    items.value = []
    total.value = 0
  } finally {
    loading.value = false
  }
}

function search(): void {
  pageNumber.value = 1
  void load()
}

function resetFilters(): void {
  filters.keyword = ''
  filters.freightStatus = null
  filters.auditStatus = null
  sortBy.value = 'id'
  sortOrder.value = 'desc'
  pageNumber.value = 1
  void load()
}

function onSizeChange(): void {
  pageNumber.value = 1
  void load()
}

function onSortChange({ prop, order }: { prop: string | null; order: string | null }): void {
  if (!prop || !order) {
    sortBy.value = 'id'
    sortOrder.value = 'desc'
  } else {
    sortBy.value = prop
    sortOrder.value = order === 'ascending' ? 'asc' : 'desc'
  }
  pageNumber.value = 1
  void load()
}
</script>

<style scoped>
.list-tip {
  margin-bottom: 10px;
  font-size: 12px;
}

.sub-text {
  font-size: 12px;
}
</style>
