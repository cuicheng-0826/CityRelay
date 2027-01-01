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
          取消管理员审核后，货源由发布人自行上架；本页仅提供只读查询，不提供审核或修改操作。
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
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { getAdminFreightsApi } from '@/api'
import { CityOptionsByProvince, ProvinceOptions } from '@/data/regions'
import { useAuthStore } from '@/stores/auth'
import {
  FreightAuditStatus,
  FreightAuditStatusLabels,
  FreightPricingType,
  FreightStatus,
  FreightStatusLabels,
  FreightVisibilityTypeLabels,
  PermissionCodes,
  labelOf
} from '@/types/enums'
import type { AdminFreightListItemDto } from '@/types/models'
import { formatDateTime, formatMoney } from '@/utils/format'

const auth = useAuthStore()
const allowed = computed(() => auth.hasPermission(PermissionCodes.FreightAudit))

const loading = ref(false)
const items = ref<AdminFreightListItemDto[]>([])
const pageNumber = ref(1)
const pageSize = ref(20)
const total = ref(0)
const sortBy = ref('id')
const sortOrder = ref<'asc' | 'desc'>('desc')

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
