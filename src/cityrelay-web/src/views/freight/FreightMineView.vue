<template>
  <div class="page-container">
    <div class="page-card">
      <div class="page-header">
        <h3>我的货源</h3>
        <el-button type="primary" @click="router.push('/freights/new')">发布货源</el-button>
      </div>

      <el-table v-loading="loading" :data="freights" border>
        <el-table-column prop="freightNo" label="货源编号" width="150" />
        <el-table-column prop="freightTitle" label="货源标题" min-width="160" show-overflow-tooltip />
        <el-table-column prop="cargoName" label="货物名称" width="120" show-overflow-tooltip />
        <el-table-column label="起点" width="140">
          <template #default="{ row }">{{ row.originProvinceCode }} / {{ row.originCityCode }}</template>
        </el-table-column>
        <el-table-column label="终点" width="140">
          <template #default="{ row }">
            {{ row.destinationProvinceCode }} / {{ row.destinationCityCode }}
          </template>
        </el-table-column>
        <el-table-column label="定价" width="120">
          <template #default="{ row }">
            {{ labelOf(FreightPricingTypeLabels, row.pricingType) }}
          </template>
        </el-table-column>
        <el-table-column label="预期价格" width="120">
          <template #default="{ row }">{{ formatMoney(row.expectedPrice, row.currencyCode) }}</template>
        </el-table-column>
        <el-table-column label="状态" width="100">
          <template #default="{ row }">
            <el-tag :type="statusTag(row.freightStatus)" size="small">
              {{ labelOf(FreightStatusLabels, row.freightStatus) }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="审核状态" width="100">
          <template #default="{ row }">
            <el-tag :type="auditTag(row.auditStatus)" size="small">
              {{ labelOf(FreightAuditStatusLabels, row.auditStatus) }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="操作" width="340" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" @click="router.push(`/freights/${row.id}`)">详情</el-button>
            <el-button
              v-if="row.freightStatus !== FreightStatus.Dealed"
              link
              type="primary"
              @click="router.push(`/freights/${row.id}/edit`)"
            >
              修改
            </el-button>
            <el-button
              v-if="canPublish(row.freightStatus)"
              link
              type="success"
              @click="changeStatus(row.id, FreightStatus.Recruiting, '上架')"
            >
              上架
            </el-button>
            <el-button
              v-if="row.freightStatus === FreightStatus.Recruiting"
              link
              type="warning"
              @click="changeStatus(row.id, FreightStatus.Paused, '暂停')"
            >
              暂停
            </el-button>
            <el-button
              v-if="row.freightStatus === FreightStatus.Paused"
              link
              type="primary"
              @click="changeStatus(row.id, FreightStatus.Recruiting, '恢复')"
            >
              恢复
            </el-button>
            <el-button
              v-if="canOffline(row.freightStatus)"
              link
              type="danger"
              @click="changeStatus(row.id, FreightStatus.Offline, '下架')"
            >
              下架
            </el-button>
          </template>
        </el-table-column>
      </el-table>

      <div class="pagination-bar">
        <el-pagination
          v-model:current-page="pageIndex"
          v-model:page-size="pageSize"
          :total="total"
          :page-sizes="[10, 20, 50]"
          layout="total, sizes, prev, pager, next"
          @current-change="load"
          @size-change="onSizeChange"
        />
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { ElMessage, ElMessageBox } from 'element-plus'
import { changeFreightStatusApi, getFreightApi, getMyFreightsApi } from '@/api'
import type { FreightListItemDto } from '@/types/models'
import {
  FreightAuditStatus,
  FreightAuditStatusLabels,
  FreightPricingTypeLabels,
  FreightStatus,
  FreightStatusLabels,
  labelOf
} from '@/types/enums'
import { formatMoney } from '@/utils/format'

const router = useRouter()

const loading = ref(false)
const freights = ref<FreightListItemDto[]>([])
const pageIndex = ref(1)
const pageSize = ref(20)
const total = ref(0)

function statusTag(status: number): 'success' | 'warning' | 'info' | 'danger' {
  if (status === FreightStatus.Recruiting) return 'success'
  if (status === FreightStatus.Paused || status === FreightStatus.PendingAudit) return 'warning'
  if (status === FreightStatus.Dealed) return 'danger'
  return 'info'
}

function auditTag(status: number): 'success' | 'warning' | 'info' | 'danger' {
  if (status === FreightAuditStatus.Approved) return 'success'
  if (status === FreightAuditStatus.Pending) return 'warning'
  if (status === FreightAuditStatus.Rejected) return 'danger'
  return 'info'
}

function canPublish(status: number): boolean {
  return (
    status === FreightStatus.Draft ||
    status === FreightStatus.Offline ||
    status === FreightStatus.PendingAudit
  )
}

function canOffline(status: number): boolean {
  return (
    status === FreightStatus.Draft ||
    status === FreightStatus.PendingAudit ||
    status === FreightStatus.Recruiting ||
    status === FreightStatus.Paused
  )
}

onMounted(load)

async function load(): Promise<void> {
  loading.value = true
  try {
    const result = await getMyFreightsApi(pageIndex.value, pageSize.value)
    freights.value = result.items
    total.value = result.totalCount
  } catch {
    freights.value = []
  } finally {
    loading.value = false
  }
}

function onSizeChange(): void {
  pageIndex.value = 1
  void load()
}

async function changeStatus(freightId: number, targetStatus: number, label: string): Promise<void> {
  try {
    await ElMessageBox.confirm(`确认${label}该货源吗？`, `货源${label}`, { type: 'warning' })
  } catch {
    return
  }
  try {
    // 列表项不含 RowVersion，操作前先读取详情获取最新并发令牌。
    const detail = await getFreightApi(freightId)
    await changeFreightStatusApi(freightId, targetStatus, detail.rowVersion)
    ElMessage.success(`已${label}`)
    await load()
  } catch {
    // 已统一提示。
  }
}
</script>
